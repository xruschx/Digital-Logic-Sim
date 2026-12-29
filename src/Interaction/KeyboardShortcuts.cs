using DigitalLogicSimEvoMod.App;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers.Input;

namespace DigitalLogicSimEvoMod.Interaction
{
	public static class KeyboardShortcuts
	{
		// ---- Main Menu shortcuts
		public static bool MainMenu_NewProjectShortcutTriggered => CtrlShortcutTriggered(KeyCode.N);
		public static bool MainMenu_OpenProjectShortcutTriggered => CtrlShortcutTriggered(KeyCode.O);
		public static bool MainMenu_LoadStateShortcutTriggered => CtrlShortcutTriggered(KeyCode.L);
		public static bool MainMenu_SettingsShortcutTriggered => CtrlShortcutTriggered(KeyCode.S);
		public static bool MainMenu_QuitShortcutTriggered => CtrlShortcutTriggered(KeyCode.Q);

		// ---- Bottom Bar Menu shortcuts ----
		public static bool SaveStateShortcutTriggered => CtrlShortcutTriggered(KeyCode.S);
		public static bool SaveChipShortcutTriggered => CtrlShiftShortcutTriggered(KeyCode.S);
		public static bool LibraryShortcutTriggered => CtrlShortcutTriggered(KeyCode.L);
		public static bool PreferencesShortcutTriggered => CtrlShortcutTriggered(KeyCode.P);
		public static bool CreateNewChipShortcutTriggered => CtrlShortcutTriggered(KeyCode.N);
		public static bool QuitToMainMenuShortcutTriggered => CtrlShortcutTriggered(KeyCode.Q);
		public static bool SearchShortcutTriggered => CtrlShortcutTriggered(KeyCode.F);


		// ---- Misc shortcuts ----
		public static bool DuplicateShortcutTriggered => MultiModeHeld && InputHelper.IsKeyDownThisFrame(KeyCode.D);
		public static bool CopyShortcutTriggered => CtrlShortcutTriggered(KeyCode.C);
		public static bool PasteShortcutTriggered => CtrlShortcutTriggered(KeyCode.V);
		public static bool ToggleGridShortcutTriggered => CtrlShortcutTriggered(KeyCode.G);
		public static bool ToggleSidebarShortcutTriggered => CtrlShortcutTriggered(KeyCode.B);
		public static bool ResetCameraShortcutTriggered => CtrlShortcutTriggered(KeyCode.R);
		public static bool UndoShortcutTriggered => CtrlShortcutTriggered(KeyCode.Z);
		public static bool RedoShortcutTriggered => CtrlShiftShortcutTriggered(KeyCode.Z);

		// ---- Single key shortcuts ----
		public static bool CancelShortcutTriggered => InputHelper.IsKeyDownThisFrame(KeyCode.Escape);
		public static bool ConfirmShortcutTriggered => InputHelper.IsKeyDownThisFrame(KeyCode.Return) || InputHelper.IsKeyDownThisFrame(KeyCode.KeypadEnter);
		public static bool DeleteShortcutTriggered => InputHelper.IsKeyDownThisFrame(KeyCode.Backspace) || InputHelper.IsKeyDownThisFrame(KeyCode.Delete);
		public static bool RotateShortcutTriggered => InputHelper.IsKeyDownThisFrame(KeyCode.Tab) && !AnyModifierHeld;
		public static bool TogglePinNamesShortcutTriggered => InputHelper.IsKeyDownThisFrame(KeyCode.F7) && !AnyModifierHeld;
		public static bool ToggleStraightWiresShortcutTriggered => InputHelper.IsKeyDownThisFrame(KeyCode.F8) && !AnyModifierHeld;
		public static bool SimNextStepShortcutTriggered => InputHelper.IsKeyDownThisFrame(KeyCode.Space) && !InputHelper.ShortcutModifierIsHeld;
		public static bool SimPauseToggleShortcutTriggered => CtrlShortcutTriggered(KeyCode.Space);

		// ---- Camera shortcuts (active for as long as the keys are held) ----
		// Note: shift is allowed when zooming, since it's needed for typing '+' on many keyboard layouts
		public static bool ZoomInShortcutHeld => ZoomModifierHeld && (InputHelper.IsKeyHeld(KeyCode.Plus) || InputHelper.IsKeyHeld(KeyCode.KeypadPlus));
		public static bool ZoomOutShortcutHeld => ZoomModifierHeld && (InputHelper.IsKeyHeld(KeyCode.Minus) || InputHelper.IsKeyHeld(KeyCode.KeypadMinus));

		public static Vector2 PanDirectionHeld
		{
			get
			{
				Vector2 dir = Vector2.zero;
				PanKeyBindings keys = Main.ActiveAppSettings.PanKeys; // arrow keys by default
				if (PanKeyHeld(keys.Left)) dir += Vector2.left;
				if (PanKeyHeld(keys.Right)) dir += Vector2.right;
				if (PanKeyHeld(keys.Up)) dir += Vector2.up;
				if (PanKeyHeld(keys.Down)) dir += Vector2.down;
				return dir;
			}
		}

		// ---- Dev shortcuts ----
		public static bool OpenSaveDataFolderShortcutTriggered => InputHelper.IsKeyDownThisFrame(KeyCode.O) && InputHelper.ShortcutModifierIsHeld && InputHelper.ShiftIsHeld && InputHelper.AltIsHeld;

		// ---- Modifiers ----
		public static bool SnapModeHeld => InputHelper.ShortcutModifierIsHeld;

		// In "Multi-mode", placed chips will be duplicated once placed to allow placing again; selecting a chip will add it to the current selection; etc.
		public static bool MultiModeHeld => InputHelper.AltIsHeld || InputHelper.ShiftIsHeld;
		public static bool StraightLineModeHeld => InputHelper.ShiftIsHeld;
		public static bool StraightLineModeTriggered => InputHelper.IsKeyDownThisFrame(KeyCode.LeftShift);
		public static bool CameraActionKeyHeld => InputHelper.AltIsHeld;
		public static bool TakeFirstFromCollectionModifierHeld => InputHelper.ShortcutModifierIsHeld || InputHelper.AltIsHeld || InputHelper.ShiftIsHeld;

		// Letters and numbers don't pan while a modifier is held, so that the view doesn't move when using shortcuts such as ctrl+S or shift+D
		static bool PanKeyHeld(KeyCode key) => InputHelper.IsKeyHeld(key) && !(PanKeyBindings.IsCharacterKey(key) && AnyModifierHeld);
		static bool AnyModifierHeld => InputHelper.CtrlIsHeld || InputHelper.ShiftIsHeld || InputHelper.AltIsHeld || InputHelper.CommandIsHeld;

		static bool ZoomModifierHeld => InputHelper.ShortcutModifierIsHeld && !InputHelper.AltIsHeld;

		// ---- Helpers ----
		// Note: on macOS, the command key can be used in place of ctrl
		static bool CtrlShortcutTriggered(KeyCode key) => InputHelper.IsKeyDownThisFrame(key) && InputHelper.ShortcutModifierIsHeld && !(InputHelper.AltIsHeld || InputHelper.ShiftIsHeld);
		static bool CtrlShiftShortcutTriggered(KeyCode key) => InputHelper.IsKeyDownThisFrame(key) && InputHelper.ShortcutModifierIsHeld && InputHelper.ShiftIsHeld && !(InputHelper.AltIsHeld);
	}
}