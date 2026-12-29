using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers.Input;
using DigitalLogicSimEvoMod.Seb.SebVis;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	public static class RebindKeyChipMenu
	{
		public const string allowedChars = "1234567890QWERTYUIOPASDFGHJKLZXCVBNM";
		static SubChipInstance keyChip;
		static string chosenKey;

		public static void DrawMenu()
		{
			MenuHelper.DrawBackgroundOverlay();
			Draw.ID panelID = Seb.SebVis.UI.UI.ReservePanel();
			DrawSettings.UIThemeDLS theme = DrawSettings.ActiveUITheme;

			Vector2 pos = Seb.SebVis.UI.UI.Centre + Vector2.up * (Seb.SebVis.UI.UI.HalfHeight * 0.25f);

			using (Seb.SebVis.UI.UI.BeginBoundsScope(true))
			{
				if (InputHelper.AnyKeyOrMouseDownThisFrame && !string.IsNullOrEmpty(InputHelper.InputStringThisFrame))
				{
					char activeChar = char.ToUpperInvariant(InputHelper.InputStringThisFrame[0]);
					if (allowedChars.Contains(activeChar))
					{
						chosenKey = activeChar.ToString();
					}
				}

				Seb.SebVis.UI.UI.DrawText("Press a key to rebind\n (alphanumeric only)", theme.FontBold, theme.FontSizeRegular, pos, Anchor.TextCentre, Color.white * 0.8f);

				Seb.SebVis.UI.UI.DrawPanel(Seb.SebVis.UI.UI.PrevBounds.CentreBottom + Vector2.down, Vector2.one * 3.5f, new Color(0.1f, 0.1f, 0.1f), Anchor.CentreTop);
				Seb.SebVis.UI.UI.DrawText(chosenKey, theme.FontBold, theme.FontSizeRegular * 1.5f, Seb.SebVis.UI.UI.PrevBounds.Centre, Anchor.TextCentre, Color.white);

				MenuHelper.CancelConfirmResult result = MenuHelper.DrawCancelConfirmButtons(Seb.SebVis.UI.UI.GetCurrentBoundsScope().BottomLeft, Seb.SebVis.UI.UI.GetCurrentBoundsScope().Width, true);
				MenuHelper.DrawReservedMenuPanel(panelID, Seb.SebVis.UI.UI.GetCurrentBoundsScope());

				if (result == MenuHelper.CancelConfirmResult.Cancel)
				{
					UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
				}
				else if (result == MenuHelper.CancelConfirmResult.Confirm)
				{
					Project.ActiveProject.NotifyKeyChipBindingChanged(keyChip, chosenKey[0]);
					UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
				}
			}
		}

		public static void OnMenuOpened()
		{
			keyChip = (SubChipInstance)ContextMenu.interactionContext;
			chosenKey = keyChip.activationKeyString;
		}
	}
}