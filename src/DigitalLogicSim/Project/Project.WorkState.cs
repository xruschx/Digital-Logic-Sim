using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DLS.Description;
using DLS.Graphics;
using DLS.SaveSystem;
using DLS.Simulation;
using Debug = Seb.Engine.Debug;

namespace DLS.DigitalLogicSim
{
	// Saving and restoring the current state of work (independently of saving the chip itself). There is one saved state per project.
	public partial class Project
	{
		const int SimThreadTimeoutMs = 5000;

		// The chip that the saved state belongs to, and what it looked like at that time (null if state hasn't been saved or restored since opening the project)
		DevChipInstance workStateChip;
		ChipDescription workStateDescription;

		// Action to be run by the simulation thread in between two steps
		volatile Action simThreadAction;

		public void SaveWorkState()
		{
			// Elements which are still being placed or moved are not part of the chip yet
			if (controller.IsPlacingOrMovingElementOrCreatingWire) controller.CancelEverything();

			try
			{
				WorkState state = CreateWorkState();
				Saver.SaveWorkState(state, description.ProjectName);
				workStateChip = editModeChip;
				workStateDescription = state.Chip;
				StatusMessageUI.Show("State saved");
			}
			catch (Exception e)
			{
				Debug.LogError("Failed to save state: " + e);
				StatusMessageUI.ShowError(e is UnauthorizedAccessException ? "State not saved: access denied" : "State not saved: " + e.Message);
			}
		}

		// Restore the saved state of this project. Returns false if there is none, or if it can't be restored.
		// Must be called before the simulation is started.
		public bool TryRestoreWorkState()
		{
			try
			{
				WorkState state = Loader.LoadWorkState(description.ProjectName);
				if (state == null) return false;

				RestoreWorkState(state);
				return true;
			}
			catch (Exception e)
			{
				Debug.LogError("Failed to restore state: " + e);
				StatusMessageUI.ShowError("The saved state could not be restored");
				return false;
			}
		}

		// If the player saves the chip which the saved state belongs to, then the state has to be updated as well.
		// (otherwise it would bring back an outdated version of the chip)
		public void UpdateWorkStateAfterChipSaved()
		{
			bool isWorkStateChip = editModeChip == workStateChip;
			isWorkStateChip |= ChipDescription.NameMatch(Loader.TryLoadWorkState(description.ProjectName)?.Chip.Name, editModeChip.ChipName);

			if (isWorkStateChip) SaveWorkState();
		}

		// Test if the current contents of the edited chip are the same as in the saved state
		public bool WorkStateIsUpToDate()
		{
			if (editModeChip != workStateChip) return false;

			ChipDescription current = DescriptionCreator.CreateChipDescription(editModeChip);
			current.Colour = workStateDescription.Colour; // (random if chip has never been saved)
			return !EditedChipDiffersFrom(workStateDescription, current);
		}

		void RenameChipInWorkState(string nameOld, string nameNew)
		{
			WorkState state = Loader.TryLoadWorkState(description.ProjectName);
			if (state == null) return;

			if (state.Chip.NameMatch(nameOld)) state.Chip.Name = nameNew;

			for (int i = 0; i < state.Chip.SubChips.Length; i++)
			{
				if (ChipDescription.NameMatch(state.Chip.SubChips[i].Name, nameOld)) state.Chip.SubChips[i].Name = nameNew;
			}

			for (int i = 0; i < state.Views.Length; i++)
			{
				if (ChipDescription.NameMatch(state.Views[i].ChipName, nameOld)) state.Views[i].ChipName = nameNew;
			}

			Saver.SaveWorkState(state, description.ProjectName);
		}

		void DeleteWorkStateOfChip(string chipName)
		{
			WorkState state = Loader.TryLoadWorkState(description.ProjectName);
			if (state != null && state.Chip.NameMatch(chipName)) Saver.DeleteWorkState(description.ProjectName);
		}

		WorkState CreateWorkState()
		{
			WorkState state = new()
			{
				Chip = DescriptionCreator.CreateChipDescription(editModeChip),
				ViewedSubChipIDs = chipViewStack.SkipLast(1).Reverse().Select(c => c.SimChip.ID).ToArray(),
				Views = CameraController.GetChipViews(),
				GridDisplayMode = description.Prefs_GridDisplayMode,
				PinNamesToggledOn = PinNameDisplayIsTabToggledOn,
				SimPaused = simPaused,
				InputPinStates = editModeChip.GetInputPins().ToDictionary(p => p.ID, p => p.Pin.PlayerInputState)
			};

			RunOnSimThread(() =>
			{
				state.SimulationFrame = Simulator.simulationFrame;
				state.Simulation = SimChipState.Capture(rootSimChip);
			});

			return state;
		}

		void RestoreWorkState(WorkState state)
		{
			ChipDescription chipDesc = state.Chip;
			UpgradeHelper.ApplyVersionChanges([chipDesc]);

			if (string.IsNullOrEmpty(chipDesc.Name) || !chipLibrary.TryGetChipDescription(chipDesc.Name, out ChipDescription lastSavedDesc))
			{
				chipDesc.Name = string.Empty;
				lastSavedDesc = null;
			}
			else
			{
				// Other chips may have been edited since then, so make sure that the chip doesn't end up containing itself
				chipDesc.SubChips = chipDesc.SubChips.Where(s => !IsOrContainsChip(s.Name, chipDesc.Name)).ToArray();
			}

			// ---- Chip ----
			// Subchips which no longer exist are skipped, so the simulation has to be built from what has actually been loaded
			DevChipInstance devChip = DevChipInstance.LoadFromDescriptionTest(chipDesc, chipLibrary).devChip;
			SimChip simChip = Simulator.BuildSimChip(DescriptionCreator.CreateChipDescription(devChip), chipLibrary);
			devChip.LastSavedDescription = lastSavedDesc;
			devChip.SetSimChip(simChip);

			// ---- Simulation ----
			state.Simulation.ApplyTo(simChip);
			RestoreInputPins(devChip, state.InputPinStates);
			Simulator.simulationFrame = state.SimulationFrame;
			description.Prefs_SimPaused = state.SimPaused;

			// ---- View ----
			controller = new ChipInteractionController(this);
			SetNewActiveDevChip(devChip);
			description.Prefs_GridDisplayMode = state.GridDisplayMode;
			PinNameDisplayIsTabToggledOn = state.PinNamesToggledOn;
			CameraController.SetChipViews(state.Views);

			foreach (int subChipID in state.ViewedSubChipIDs)
			{
				SubChipInstance subChip = ViewedChip.GetSubchips().FirstOrDefault(s => s.ID == subChipID);
				if (subChip is not { ChipType: ChipType.Custom }) break;
				EnterViewMode(subChip);
			}

			workStateChip = devChip;
			workStateDescription = chipDesc;
		}

		static void RestoreInputPins(DevChipInstance devChip, Dictionary<int, uint> inputPinStates)
		{
			foreach (DevPinInstance inputPin in devChip.GetInputPins())
			{
				if (!inputPinStates.TryGetValue(inputPin.ID, out uint pinState)) continue;

				inputPin.Pin.PlayerInputState = pinState;
				inputPin.Pin.State = pinState;
				devChip.SimChip.GetSimPinFromAddress(inputPin.Pin.Address).State = pinState;
			}
		}

		bool IsOrContainsChip(string chipName, string targetName)
		{
			if (ChipDescription.NameMatch(chipName, targetName)) return true;
			return chipLibrary.TryGetChipDescription(chipName, out ChipDescription desc) && ChipContainsSubchipDirectlyOrIndirectly(desc, targetName);
		}

		// Run action on the simulation thread (in between two steps, with all modifications applied), and wait for it to finish
		void RunOnSimThread(Action action)
		{
			if (!simThreadActive)
			{
				Simulator.ApplyModifications();
				action();
				return;
			}

			Task task = new(action);
			simThreadAction = () => task.RunSynchronously(TaskScheduler.Default);
			if (!task.Wait(SimThreadTimeoutMs)) throw new TimeoutException("simulation is not responding");
		}

		// Called from the simulation thread
		void RunPendingSimThreadAction()
		{
			Action action = simThreadAction;
			if (action == null) return;

			simThreadAction = null;
			action();
		}
	}
}
