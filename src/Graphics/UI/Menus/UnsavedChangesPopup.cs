using System;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	public static class UnsavedChangesPopup
	{
		static Action<bool> onClosedCallback; // false = cancel, true = continue

		public static void DrawMenu()
		{
			MenuHelper.CancelConfirmResult result = MenuHelper.DrawConfirmationPopup("The current chip has unsaved changes.\nAre you sure you want to continue?");
			if (result == MenuHelper.CancelConfirmResult.None) return;

			UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
			onClosedCallback?.Invoke(result == MenuHelper.CancelConfirmResult.Confirm);
		}

		public static void OpenPopup(Action<bool> callback)
		{
			onClosedCallback = callback;
			UIDrawer.SetActiveMenu(UIDrawer.MenuType.UnsavedChanges);
		}
	}
}
