using DigitalLogicSimEvoMod.Interaction;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers.Input;
using DigitalLogicSimEvoMod.Seb.Helpers.Input.Source;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	// Displayed when the player tries to close the window.
	// This is drawn on top of whatever menu is currently open (instead of replacing it), so that nothing gets lost if the player decides to stay.
	public static class ExitConfirmationPopup
	{
		static BlockedInputSource blockedInput;

		public static bool IsOpen { get; private set; }

		public static void Open()
		{
			if (IsOpen) return;

			IsOpen = true;
			blockedInput = new BlockedInputSource(InputHelper.MousePos);
		}

		public static void Reset() => IsOpen = false;

		// Prevent everything beneath the popup from receiving input. The returned input source must be restored before drawing the popup.
		public static IInputSource BlockInputIfOpen()
		{
			IInputSource inputSource = InputHelper.InputSource;
			if (IsOpen) InputHelper.InputSource = blockedInput;
			return inputSource;
		}

		public static void DrawIfOpen()
		{
			if (!IsOpen) return;

			string text = "Are you sure you want to close the application?";
			if (UIDrawer.ActiveMenu != UIDrawer.MenuType.MainMenu) text += "\nAny unsaved changes will be lost.";

			using (Seb.SebVis.UI.UI.CreateFullWidthUIScope())
			{
				MenuHelper.CancelConfirmResult result = MenuHelper.DrawConfirmationPopup(text);
				if (result != MenuHelper.CancelConfirmResult.None) IsOpen = false;
				if (result == MenuHelper.CancelConfirmResult.Confirm) AppInfo.Quit();
			}

			InteractionState.MouseIsOverUI = true;
		}
	}
}
