using DLS.DigitalLogicSim;
using Seb.Engine;
using Seb.Helpers;
using Seb.Vis;
using Seb.Vis.UI;

namespace DLS.Graphics
{
	// Menu for changing the colour of a single chip. The chip is displayed in the selected colour while the menu is open.
	public static class ChipColourMenu
	{
		const float width = 18;
		const float distanceFromEdge = 4;

		static readonly ColourSelector colourSelector = new("ChipColourMenu");

		// ---- State ----
		static SubChipInstance subChip;
		static Color? originalColour;
		static Color initialSelectedColour;
		static bool drawOnRight;

		public static void OnMenuOpened()
		{
			subChip = (SubChipInstance)ContextMenu.interactionContext;
			originalColour = subChip.CustomColour;
			colourSelector.SetColour(subChip.Colour);
			initialSelectedColour = colourSelector.Colour;

			// Keep the chip visible by drawing the menu on the opposite side of the screen (mouse is close to the chip, since this is opened from its context menu)
			drawOnRight = InputHelper.MousePos.x < Screen.width / 2f;
		}

		public static void DrawMenu()
		{
			const float spacing = UILayoutHelper.DefaultSpacing;
			Draw.ID panelID = UI.ReservePanel();

			float left = drawOnRight ? UI.Width - SidebarUI.Width - distanceFromEdge - width : distanceFromEdge;
			Vector2 topLeft = new(left, UI.Height / 2 + width * 0.65f);

			using (UI.BeginBoundsScope(true))
			{
				MenuHelper.CancelConfirmResult result = MenuHelper.DrawCancelConfirmButtons(topLeft, width, false);
				Color selectedColour = colourSelector.Draw(UI.PrevBounds.BottomLeft + Vector2.down * spacing, width, spacing);
				bool hasChanged = selectedColour != initialSelectedColour;
				MenuHelper.DrawReservedMenuPanel(panelID, UI.GetCurrentBoundsScope());

				subChip.CustomColour = hasChanged && result != MenuHelper.CancelConfirmResult.Cancel ? selectedColour : originalColour;

				if (result == MenuHelper.CancelConfirmResult.None) return;

				if (result == MenuHelper.CancelConfirmResult.Confirm && hasChanged)
				{
					Project.ActiveProject.controller.ActiveDevChip.UndoController.RecordChangeColour(subChip, originalColour);
				}

				UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
			}
		}
	}
}
