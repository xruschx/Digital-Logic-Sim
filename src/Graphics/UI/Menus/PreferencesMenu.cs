using System;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Interaction;
using DigitalLogicSimEvoMod.App;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers.Input;
using DigitalLogicSimEvoMod.Seb.SebVis;
using DigitalLogicSimEvoMod.Seb.SebVis.UI;
using DigitalLogicSimEvoMod.Seb.Types;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	public static class PreferencesMenu
	{
		const float entryHeight = 2.5f;
		const float entrySpacing = 0.45f;
		const float menuWidth = 55;
		const float verticalOffset = 25.5f;

		public const int DisplayMode_Always = 0;
		public const int DisplayMode_OnHover = 1;
		public const int DisplayMode_KeyToggle = 2;

		public const int StarredChipsLocation_BottomBar = 0;
		public const int StarredChipsLocation_Sidebar = 1;

		public const int StraightWires_HoldKey = 0;
		public const int StraightWires_IfGridShown = 1;
		public const int StraightWires_Always = 2;

		static readonly string[] PinDisplayOptions =
		[
			"Always",
			"On Hover",
			"F7 to Toggle",
		];

		static readonly string[] OffOnOptions =
		[
			"Off",
			"On"
		];

		static readonly string[] StarredChipsLocationOptions =
		[
			"Bottom Bar",
			"Sidebar"
		];

		static readonly string[] SnappingOptions =
		[
			"Hold " + InputHelper.ShortcutModifierName,
			"If Grid Shown",
			"Always"
		];

		static readonly string[] StraightWireOptions =
		[
			"Hold Shift",
			"If Grid Shown",
			"Always"
		];

		static readonly string[] SimulationStatusOptions =
		[
			"Active",
			"Paused"
		];

		static readonly Vector2 entrySize = new(menuWidth, entryHeight);
		static readonly Vector2 settingFieldSize = new(entrySize.x / 3, entrySize.y);

		// ---- State ----
		static readonly UIHandle ID_MainPinNames = new("PREFS_MainPinNames");
		static readonly UIHandle ID_ChipPinNames = new("PREFS_ChipPinNames");
		static readonly UIHandle ID_GateNames = new("PREFS_GateNames");
		static readonly UIHandle ID_GridDisplay = new("PREFS_GridDisplay");
		static readonly UIHandle ID_StarredChipsLocation = new("PREFS_StarredChipsLocation");
		static readonly UIHandle ID_Snapping = new("PREFS_Snapping");
		static readonly UIHandle ID_StraightWires = new("PREFS_StraightWires");
		static readonly UIHandle ID_SimStatus = new("PREFS_SimStatus");
		static readonly UIHandle ID_SimFrequencyField = new("PREFS_SimTickTarget");
		static readonly UIHandle ID_ClockSpeedInput = new("PREFS_ClockSpeed");

		static readonly string showGridLabel = "Show grid" + CreateShortcutString(InputHelper.ShortcutModifierName + "+G");
		static readonly string starredChipsLocationLabel = "Show starred chips in" + CreateShortcutString(InputHelper.ShortcutModifierName + "+B");
		static readonly string straightWiresLabel = "Straight wires" + CreateShortcutString("F8");
		static readonly string simStatusLabel = "Sim Status" + CreateShortcutString("Ctrl+Space"); // (cmd+space is reserved by macOS)
		static readonly Func<string, bool> integerInputValidator = ValidateIntegerInput;

		static double simAvgTicksPerSec_delayedRefreshForUI;
		static float lastSimAvgTicksPerSecRefreshTime;
		static float lastSimTickRateSetTime;
		static ProjectDescription originalProjectDesc;
		static string currentSimSpeedString = string.Empty;
		static Color currentSimSpeedStringColour;
		static PanKeyBindings panKeys;
		static PanDirection? panDirectionToRebind; // currently waiting for a key to be pressed for this direction


		public static void DrawMenu(Project project)
		{
			//HandleKeyboardShortcuts();

			DrawSettings.UIThemeDLS theme = DrawSettings.ActiveUITheme;
			MenuHelper.DrawBackgroundOverlay();
			Draw.ID panelID = Seb.SebVis.UI.UI.ReservePanel();
			UpdateSimSpeedString(project);

			// While choosing a key, don't let escape/enter close the menu
			bool wasChoosingPanKey = panDirectionToRebind.HasValue;
			if (panDirectionToRebind is { } directionToRebind) HandlePanKeyInput(directionToRebind);

			const int inputTextPad = 1;
			const float headerSpacing = 1.5f;
			Color labelCol = Color.white;
			Color headerCol = new(0.46f, 1, 0.54f);
			Vector2 topLeft = Seb.SebVis.UI.UI.Centre + new Vector2(-menuWidth / 2, verticalOffset);
			Vector2 labelPosCurr = topLeft;

			using (Seb.SebVis.UI.UI.BeginBoundsScope(true))
			{
				// ---- Draw settings ----
				DrawHeader("DISPLAY:");
				int mainPinNamesMode = DrawNextWheel("Show I/O pin names", PinDisplayOptions, ID_MainPinNames);
				int chipPinNamesMode = DrawNextWheel("Show chip pin names", PinDisplayOptions, ID_ChipPinNames);
				bool showGateNames = DrawNextWheel("Show logic gate names", OffOnOptions, ID_GateNames) == 1;
				int gridDisplayMode = DrawNextWheel(showGridLabel, OffOnOptions, ID_GridDisplay);
				int starredChipsLocation = DrawNextWheel(starredChipsLocationLabel, StarredChipsLocationOptions, ID_StarredChipsLocation);
				DrawPanKeysEntry("Move view left / right", PanDirection.Left, PanDirection.Right);
				DrawPanKeysEntry("Move view up / down", PanDirection.Up, PanDirection.Down);
				DrawHeader("EDITING:");
				int snappingMode = DrawNextWheel("Snap to grid", SnappingOptions, ID_Snapping);
				int straightWireMode = DrawNextWheel(straightWiresLabel, StraightWireOptions, ID_StraightWires);

				DrawHeader("SIMULATION:");
				bool pauseSim = MenuHelper.LabeledOptionsWheel(simStatusLabel, labelCol, labelPosCurr, entrySize, ID_SimStatus, SimulationStatusOptions, settingFieldSize.x, true) == 1;
				AddSpacing();
				InputFieldState clockSpeedInputFieldState = MenuHelper.LabeledInputField("Steps per clock tick", labelCol, labelPosCurr, entrySize, ID_ClockSpeedInput, integerInputValidator, settingFieldSize.x, true);
				AddSpacing();
				InputFieldState freqState = MenuHelper.LabeledInputField("Steps per second (target)", labelCol, labelPosCurr, entrySize, ID_SimFrequencyField, integerInputValidator, settingFieldSize.x, true);
				AddSpacing();
				// Draw current simulation speed
				Vector2 tickLabelRight = MenuHelper.DrawLabelSectionOfLabelInputPair(labelPosCurr, entrySize, "Steps per second (current)", labelCol * 0.75f, true);
				Seb.SebVis.UI.UI.DrawPanel(tickLabelRight, settingFieldSize, new Color(0.18f, 0.18f, 0.18f), Anchor.CentreRight);
				Seb.SebVis.UI.UI.DrawText(currentSimSpeedString, theme.FontBold, theme.FontSizeRegular, tickLabelRight + new Vector2(inputTextPad - settingFieldSize.x, 0), Anchor.TextCentreLeft, currentSimSpeedStringColour);

				// Draw cancel/confirm buttons
				Vector2 buttonTopLeft = new(labelPosCurr.x, Seb.SebVis.UI.UI.PrevBounds.Bottom);
				MenuHelper.CancelConfirmResult result = MenuHelper.DrawCancelConfirmButtons(buttonTopLeft, menuWidth, true, !wasChoosingPanKey);

				// Draw menu background
				Bounds2D menuBounds = Seb.SebVis.UI.UI.GetCurrentBoundsScope();
				MenuHelper.DrawReservedMenuPanel(panelID, menuBounds);

				// ---- Handle changes ----
				if (!int.TryParse(clockSpeedInputFieldState.text, out int clockSpeed)) clockSpeed = 0;

				// Parse target sim tick rate
				if (!int.TryParse(freqState.text, out int targetSimTicksPerSecond)) targetSimTicksPerSecond = 0;
				targetSimTicksPerSecond = Mathf.Max(1, targetSimTicksPerSecond);
				if (project.targetTicksPerSecond != targetSimTicksPerSecond || project.simPaused != pauseSim) lastSimTickRateSetTime = Time.time;

				// Assign changes immediately so can see them take effect in background
				project.description.Prefs_MainPinNamesDisplayMode = mainPinNamesMode;
				project.description.Prefs_ChipPinNamesDisplayMode = chipPinNamesMode;
				project.description.Prefs_HideGateNames = !showGateNames;
				project.description.Prefs_GridDisplayMode = gridDisplayMode;
				project.description.Prefs_StarredChipsLocation = starredChipsLocation;
				project.description.Prefs_Snapping = snappingMode;
				project.description.Prefs_StraightWires = straightWireMode;
				project.description.Prefs_SimTargetStepsPerSecond = targetSimTicksPerSecond;
				project.description.Prefs_SimStepsPerClockTick = clockSpeed;
				project.description.Prefs_SimPaused = pauseSim;

				// Cancel / Confirm
				if (result == MenuHelper.CancelConfirmResult.Cancel)
				{
					// Restore original description
					project.description = originalProjectDesc;
					UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
				}
				else if (result == MenuHelper.CancelConfirmResult.Confirm)
				{
					// Save changes
					project.UpdateAndSaveProjectDescription(project.description);
					Main.SavePanKeyBindings(panKeys); // (shared between all projects)
					UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
				}
			}

			return;

			int DrawNextWheel(string label, string[] options, UIHandle id)
			{
				int index = MenuHelper.LabeledOptionsWheel(label, labelCol, labelPosCurr, entrySize, id, options, settingFieldSize.x, true);
				AddSpacing();
				return index;
			}

			void DrawPanKeysEntry(string label, PanDirection directionA, PanDirection directionB)
			{
				bool isChoosing = panDirectionToRebind == directionA || panDirectionToRebind == directionB;
				if (isChoosing) label = "Press a key" + CreateShortcutString("Backspace = default");

				const float buttonSpacing = 0.5f;
				Vector2 buttonSize = new((settingFieldSize.x - buttonSpacing) / 2, settingFieldSize.y);
				Vector2 centreRight = MenuHelper.DrawLabelSectionOfLabelInputPair(labelPosCurr, entrySize, label, labelCol, true);

				DrawPanKeyButton(directionA, centreRight + Vector2.left * (buttonSize.x + buttonSpacing), buttonSize);
				DrawPanKeyButton(directionB, centreRight, buttonSize);
				Seb.SebVis.UI.UI.OverridePreviousBounds(Bounds2D.CreateFromTopLeftAndSize(labelPosCurr, entrySize));
				AddSpacing();
			}

			void DrawPanKeyButton(PanDirection direction, Vector2 centreRight, Vector2 size)
			{
				string text = panDirectionToRebind == direction ? "..." : PanKeyBindings.GetKeyName(panKeys.Get(direction));
				if (Seb.SebVis.UI.UI.Button(text, theme.ButtonTheme, centreRight, size, true, false, Anchor.CentreRight)) panDirectionToRebind = direction;
			}

			void DrawHeader(string text)
			{
				AddHeaderSpacing();
				Seb.SebVis.UI.UI.DrawText(text, theme.FontBold, theme.FontSizeRegular, labelPosCurr, Anchor.TextCentreLeft, headerCol);
				AddHeaderSpacing();
			}

			void AddSpacing()
			{
				labelPosCurr.y -= entrySize.y + entrySpacing;
			}

			void AddHeaderSpacing()
			{
				labelPosCurr.y -= headerSpacing;
			}
		}

		public static void OnMenuOpened()
		{
			originalProjectDesc = Project.ActiveProject.description;
			panKeys = Main.ActiveAppSettings.PanKeys;
			panDirectionToRebind = null;

			UpdateUIFromDescription();

			simAvgTicksPerSec_delayedRefreshForUI = Project.ActiveProject.simAvgTicksPerSec;
			lastSimAvgTicksPerSecRefreshTime = float.MinValue;
		}

		// Assign the pressed key to the direction that is currently being rebound
		static void HandlePanKeyInput(PanDirection direction)
		{
			// Cancel (note: if one of the key buttons was clicked, it will be selected again when drawn)
			if (KeyboardShortcuts.CancelShortcutTriggered || InputHelper.IsAnyMouseButtonDownThisFrame_IgnoreConsumed())
			{
				panDirectionToRebind = null;
				return;
			}

			if (InputHelper.IsKeyDownThisFrame(KeyCode.Backspace))
			{
				panKeys.Bind(direction, PanKeyBindings.Default().Get(direction));
				panDirectionToRebind = null;
				return;
			}

			if (InputHelper.CtrlIsHeld || InputHelper.AltIsHeld || InputHelper.CommandIsHeld) return;

			foreach (KeyCode key in Enum.GetValues<KeyCode>())
			{
				if (PanKeyBindings.IsBindable(key) && InputHelper.IsKeyDownThisFrame(key))
				{
					panKeys.Bind(direction, key);
					panDirectionToRebind = null;
					return;
				}
			}
		}

		static void UpdateUIFromDescription()
		{
			// No need to update if not in menu
			if (UIDrawer.ActiveMenu != UIDrawer.MenuType.Preferences) return;

			ProjectDescription projDesc = Project.ActiveProject.description;

			// -- Wheels
			Seb.SebVis.UI.UI.GetWheelSelectorState(ID_MainPinNames).index = projDesc.Prefs_MainPinNamesDisplayMode;
			Seb.SebVis.UI.UI.GetWheelSelectorState(ID_ChipPinNames).index = projDesc.Prefs_ChipPinNamesDisplayMode;
			Seb.SebVis.UI.UI.GetWheelSelectorState(ID_GateNames).index = projDesc.Prefs_HideGateNames ? 0 : 1;
			Seb.SebVis.UI.UI.GetWheelSelectorState(ID_GridDisplay).index = projDesc.Prefs_GridDisplayMode;
			Seb.SebVis.UI.UI.GetWheelSelectorState(ID_StarredChipsLocation).index = projDesc.Prefs_StarredChipsLocation;
			Seb.SebVis.UI.UI.GetWheelSelectorState(ID_Snapping).index = projDesc.Prefs_Snapping;
			Seb.SebVis.UI.UI.GetWheelSelectorState(ID_StraightWires).index = projDesc.Prefs_StraightWires;
			Seb.SebVis.UI.UI.GetWheelSelectorState(ID_SimStatus).index = projDesc.Prefs_SimPaused ? 1 : 0;
			// -- Input fields
			Seb.SebVis.UI.UI.GetInputFieldState(ID_SimFrequencyField).SetText(projDesc.Prefs_SimTargetStepsPerSecond + "", false);
			Seb.SebVis.UI.UI.GetInputFieldState(ID_ClockSpeedInput).SetText(projDesc.Prefs_SimStepsPerClockTick + "", false);
		}

		public static void HandleKeyboardShortcuts()
		{
			bool inPrefsMenu = UIDrawer.ActiveMenu == UIDrawer.MenuType.Preferences;
			bool anyChange = false;

			if (KeyboardShortcuts.ToggleGridShortcutTriggered)
			{
				Project.ActiveProject.ToggleGridDisplay();
				anyChange = true;
			}

			// (ignored in other menus, since the change wouldn't be visible there)
			if (KeyboardShortcuts.ToggleSidebarShortcutTriggered && (inPrefsMenu || UIDrawer.ActiveMenu is UIDrawer.MenuType.None or UIDrawer.MenuType.BottomBarMenuPopup))
			{
				Project.ActiveProject.ToggleStarredChipsLocation();
				anyChange = true;
			}

			if (KeyboardShortcuts.ToggleStraightWiresShortcutTriggered && (inPrefsMenu || UIDrawer.ActiveMenu is UIDrawer.MenuType.None or UIDrawer.MenuType.BottomBarMenuPopup))
			{
				Project.ActiveProject.ToggleStraightWires();
				anyChange = true;
			}

			if (KeyboardShortcuts.SimPauseToggleShortcutTriggered)
			{
				Project.ActiveProject.description.Prefs_SimPaused = !Project.ActiveProject.description.Prefs_SimPaused;
				anyChange = true;
			}

			if (anyChange)
			{
				if (inPrefsMenu) UpdateUIFromDescription();
				else Project.ActiveProject.SaveCurrentProjectDescription();
			}
		}

		static void UpdateSimSpeedString(Project project)
		{
			// Annoying if sim tick rate value flickers too much, so use slower refresh rate for ui
			// (but if sim target rate has been recently changed, update fast so doesn't feel laggy)
			bool slowModeSimUI = Time.time - lastSimTickRateSetTime > Project.SimulationPerformanceTimeWindowSec;
			const float slowModeRefreshDelay = 0.35f;
			const float fastModeRefreshDelay = 0.05f;
			float refreshDelay = slowModeSimUI ? slowModeRefreshDelay : fastModeRefreshDelay;

			if (Time.time > lastSimAvgTicksPerSecRefreshTime + refreshDelay || Project.ActiveProject.simPaused)
			{
				simAvgTicksPerSec_delayedRefreshForUI = project.simAvgTicksPerSec;
				lastSimAvgTicksPerSecRefreshTime = Time.time;
				currentSimSpeedString = project.simPaused ? "0" : $"{simAvgTicksPerSec_delayedRefreshForUI:0}";
				currentSimSpeedStringColour = GetSimFrequencyErrorCol();
			}
		}

		static bool ValidateIntegerInput(string s)
		{
			if (string.IsNullOrEmpty(s)) return true;
			if (s.Contains(' ')) return false;
			return int.TryParse(s, out _);
		}

		static Color GetSimFrequencyErrorCol()
		{
			Color frequencyErrorCol = new(0.3f, 0.92f, 0.32f);

			if (Project.ActiveProject.simPaused)
			{
				frequencyErrorCol = new Color(1, 1, 1, 0.35f);
			}
			else
			{
				int simFreqError = Mathf.RoundToInt(Project.ActiveProject.targetTicksPerSecond - (float)Project.ActiveProject.simAvgTicksPerSec);
				if (simFreqError > 10) frequencyErrorCol = new Color(0.95f, 0.25f, 0.13f);
				else if (simFreqError > 5) frequencyErrorCol = new Color(1, 0.38f, 0.27f);
				else if (simFreqError > 2) frequencyErrorCol = new Color(1, 0.7f, 0.27f);
			}

			return frequencyErrorCol;
		}

		static string CreateShortcutString(string s) => Seb.SebVis.UI.UI.CreateColouredText("  " + s, new Color(1, 1, 1, 0.3f));
	}
}