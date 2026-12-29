using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	// Faded icon of a straight wire, displayed at the bottom right of the view while straight wires are enabled (or the key for it is held down)
	public static class StraightWiresIndicator
	{
		const float length = 3; // distance between the centres of the two points
		const float pointRadius = 0.45f;
		const float lineThickness = 0.3f;
		const float pad = 1.5f; // distance from the edges of the view

		static readonly Color col = new(1, 1, 1, 0.35f);

		public static void DrawIfActive(Project project)
		{
			if (!project.ForceStraightWires) return;

			Vector2 right = new(Seb.SebVis.UI.UI.Width - SidebarUI.Width - pad - pointRadius, BottomBarUI.Height + pad + pointRadius);
			Vector2 left = right + Vector2.left * length;

			Seb.SebVis.UI.UI.DrawCircle(left, pointRadius, col);
			Seb.SebVis.UI.UI.DrawCircle(right, pointRadius, col);
			// (ends at the edges of the points, since overlapping parts would be brighter)
			Seb.SebVis.UI.UI.DrawPanel((left + right) / 2, new Vector2(length - pointRadius * 2, lineThickness), col);
		}
	}
}
