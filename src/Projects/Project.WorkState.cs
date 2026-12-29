using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Interaction;
using DigitalLogicSimEvoMod.Graphics.UI.Menus;
using DigitalLogicSimEvoMod.SaveSystem;
using DigitalLogicSimEvoMod.Simulation;
using Debug = DigitalLogicSimEvoMod.Engine.Debug;

namespace DigitalLogicSimEvoMod.Projects
{
	// Saving and restoring the current state of work (independently of saving the chip itself).
	// A project can have any number of saved states, and the player chooses which one to load from the main menu.
	public partial class Project
	{
		const int SimThreadTimeoutMs = 5000;

		// The state that was last saved or loaded: the chip it belongs to, what the chip looked like at that time, and the file it's stored in.
		// (null if no state has been saved or loaded since opening the project)
		DevChipInstance workStateChip;
		ChipDescription workStateDescription;
		string workStatePath;

		// Action to be run by the simulation thread in between two steps
		volatile Action simThreadAction;

		// While working on the same chip, the same file is updated. Otherwise a new one is created, so that other saved states are never overwritten.
		public void SaveWorkState()
		{
			// Elements which are still being placed or moved are not part of the chip yet
			if (controller.IsPlacingOrMovingElementOrCreatingWire) controller.CancelEverything();

			try
			{
				WorkState state = CreateWorkState();
				string path = editModeChip == workStateChip ? workStatePath : Saver.CreateWorkStatePath(description.ProjectName);
				Saver.SaveWorkState(state, path);
				workStatePath = path;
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

		// Restore the given saved state of this project. Returns false if it can't be restored.
		// Must be called before the simulation is started.
		public bool TryRestoreWorkState(string path)
		{
			try
			{
				RestoreWorkState(Loader.LoadWorkState(path));
				workStatePath = path;
				return true;
			}
			catch (Exception e)
			{
				Debug.LogError("Failed to restore state: " + e);
				StatusMessageUI.ShowError("The saved state could not be restored");
				return false;
			}
		}

		// If the player saves the chip which the current state belongs to, then the state has to be updated as well.
		// (otherwise it would bring back an outdated version of the chip)
		public void UpdateWorkStateAfterChipSaved()
		{
			if (editModeChip == workStateChip) SaveWorkState();
		}

		// Test if the current contents of the edited chip are the same as in the saved state
		public bool WorkStateIsUpToDate()
		{
			if (editModeChip != workStateChip) return false;

			ChipDescription current = DescriptionCreator.CreateChipDescription(editModeChip);
			current.Colour = workStateDescription.Colour; // (random if chip has never been saved)
			return !EditedChipDiffersFrom(workStateDescription, current);
		}

		void RenameChipInWorkStates(string nameOld, string nameNew)
		{
			foreach (string path in Loader.GetWorkStatePaths(description.ProjectName))
			{
				try
				{
					WorkState state = Loader.LoadWorkState(path);
					RenameChipInWorkState(state, nameOld, nameNew);
					Saver.SaveWorkState(state, path);
				}
				catch (Exception e)
				{
					Debug.LogError("Failed to rename chip in saved state: " + e.Message);
				}
			}
		}

		static void RenameChipInWorkState(WorkState state, string nameOld, string nameNew)
		{
			if (state.Chip.NameMatch(nameOld)) state.Chip.Name = nameNew;

			for (int i = 0; i < state.Chip.SubChips.Length; i++)
			{
				if (ChipDescription.NameMatch(state.Chip.SubChips[i].Name, nameOld)) state.Chip.SubChips[i].Name = nameNew;
			}

			for (int i = 0; i < state.Views.Length; i++)
			{
				if (ChipDescription.NameMatch(state.Views[i].ChipName, nameOld)) state.Views[i].ChipName = nameNew;
			}
		}

		WorkState CreateWorkState()
		{
			WorkState state = new()
			{
				SaveTime = DateTime.Now,
				Chip = DescriptionCreator.CreateChipDescription(editModeChip),
				ViewedSubChipIDs = chipViewStack.SkipLast(1).Reverse().Select(c => c.SimChip.ID).ToArray(),
				Views = CameraController.GetChipViews(),
				GridDisplayMode = description.Prefs_GridDisplayMode,
				PinNamesToggledOn = PinNameDisplayIsToggledOn,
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
			PinNameDisplayIsToggledOn = state.PinNamesToggledOn;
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
