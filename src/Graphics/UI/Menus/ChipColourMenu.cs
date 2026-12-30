using DigitalLogicSimEvoMod.Interaction.Interfaces;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers.Input;
using DigitalLogicSimEvoMod.Seb.SebVis;
using DigitalLogicSimEvoMod.Seb.SebVis.UI;
using DigitalLogicSimEvoMod.Seb.Types;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	// Menu for changing the colour of a single element. The element is displayed in the selected colour while the menu is open.
	// The menu can be moved by dragging its header.
	public static class ChipColourMenu
	{
		const float width = 18;
		const float distanceFromEdge = 4;

		static readonly ColourSelector colourSelector = new("ChipColourMenu");

		// ---- State ----
		static IColorable element;
		static Color? originalColour;
		static Color initialSelectedColour;
		static bool drawOnRight;
		static Vector2? topLeft; // null until drawn for the first time after being opened
		static Bounds2D panelBounds; // from last frame
		static float headerBottom; // from last frame
		static Vector2? dragOffset; // from the mouse to the top left (null if not being dragged)

		public static void OnMenuOpened()
		{
			element = (IColorable)ContextMenu.interactionContext;
			originalColour = element.CustomColour;
			colourSelector.SetColour(element.Colour);
			initialSelectedColour = colourSelector.Colour;

			// Keep the element visible by drawing the menu on the opposite side of the screen (mouse is close to the element, since this is opened from its context menu)
			drawOnRight = InputHelper.MousePos.x < Screen.width / 2f;
			topLeft = null;
			dragOffset = null;
		}

		public static void DrawMenu()
		{
			const float spacing = UILayoutHelper.DefaultSpacing;
			Draw.ID panelID = Seb.SebVis.UI.UI.ReservePanel();

			Vector2 menuTopLeft = UpdatePosition();

			using (Seb.SebVis.UI.UI.BeginBoundsScope(true))
			{
				DrawHeader(menuTopLeft);
				MenuHelper.CancelConfirmResult result = MenuHelper.DrawCancelConfirmButtons(Seb.SebVis.UI.UI.PrevBounds.BottomLeft + Vector2.down * spacing, width, false);
				Color selectedColour = colourSelector.Draw(Seb.SebVis.UI.UI.PrevBounds.BottomLeft + Vector2.down * spacing, width, spacing);
				bool hasChanged = selectedColour != initialSelectedColour;
				Bounds2D contentBounds = Seb.SebVis.UI.UI.GetCurrentBoundsScope();
				panelBounds = Bounds2D.Grow(contentBounds, DrawSettings.PanelUIPadding);
				MenuHelper.DrawReservedMenuPanel(panelID, contentBounds);

				element.CustomColour = hasChanged && result != MenuHelper.CancelConfirmResult.Cancel ? selectedColour : originalColour;

				if (result == MenuHelper.CancelConfirmResult.None) return;

				if (result == MenuHelper.CancelConfirmResult.Confirm && hasChanged)
				{
					Project.ActiveProject.controller.ActiveDevChip.UndoController.RecordChangeColour(element, originalColour);
				}

				UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
			}
		}

		static bool IsMouseOverHeader => Seb.SebVis.UI.UI.MouseInsideBounds(new Bounds2D(new Vector2(panelBounds.Left, headerBottom), panelBounds.TopRight));

		static Vector2 UpdatePosition()
		{
			if (topLeft is not { } pos)
			{
				float left = drawOnRight ? Seb.SebVis.UI.UI.Width - SidebarUI.Width - distanceFromEdge - width : distanceFromEdge;
				pos = new Vector2(left, Seb.SebVis.UI.UI.Height / 2 + width * 0.75f);
				topLeft = pos;
				return pos;
			}

			Vector2 mousePos = Seb.SebVis.UI.UI.ScreenToUISpace(InputHelper.MousePos);

			if (!InputHelper.IsMouseHeld(MouseButton.Left)) dragOffset = null;
			else if (InputHelper.IsMouseDownThisFrame(MouseButton.Left) && IsMouseOverHeader) dragOffset = pos - mousePos;

			if (dragOffset is { } offset) pos = mousePos + offset;

			// Keep the entire menu on the screen (also if the window has been resized)
			const float pad = DrawSettings.PanelUIPadding / 2;
			pos.x = Mathf.Clamp(pos.x, pad, Seb.SebVis.UI.UI.Width - panelBounds.Width + pad);
			pos.y = Mathf.Clamp(pos.y, panelBounds.Height - pad, Seb.SebVis.UI.UI.Height - pad);
			topLeft = pos;
			return pos;
		}

		static void DrawHeader(Vector2 headerTopLeft)
		{
			MenuHelper.DrawPanelHeader("CHANGE COLOR", headerTopLeft, width);
			Bounds2D headerBounds = Seb.SebVis.UI.UI.PrevBounds;
			headerBottom = headerBounds.Bottom;

			// Grip (to show that the menu can be dragged)
			const float dotSpacing = 0.6f;
			Color gripCol = new(1, 1, 1, dragOffset.HasValue ? 0.9f : IsMouseOverHeader ? 0.6f : 0.3f);

			for (int i = 0; i < 6; i++)
			{
				Vector2 offset = new(-1 - i / 2 * dotSpacing, (i % 2 - 0.5f) * dotSpacing);
				Seb.SebVis.UI.UI.DrawCircle(headerBounds.CentreRight + offset, 0.14f, gripCol);
			}

			Seb.SebVis.UI.UI.OverridePreviousBounds(headerBounds);
		}
	}
}
