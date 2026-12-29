using DigitalLogicSimEvoMod.Description.Helpers;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	// Short description of a chip (if it has one), displayed while the mouse is over its button in the sidebar or bottom bar
	public static class ChipTooltipUI
	{
		// Time (in seconds) that the mouse must stay over the same chip before the tooltip starts to fade in
		const float delay = 0.4f;
		const float fadeDuration = 0.2f;

		static string requestedChipName; // chip under the mouse in the current frame
		static Vector2 pos;
		static Anchor anchor;

		static string activeChipName;
		static float hoverStartTime;

		// Request tooltip in the current frame (drawn later, so that it's on top of the rest of the UI)
		public static void Show(string chipName, Vector2 tooltipPos, Anchor tooltipAnchor)
		{
			requestedChipName = chipName;
			pos = tooltipPos;
			anchor = tooltipAnchor;
		}

		public static void Draw()
		{
			bool canDisplay = UIDrawer.ActiveMenu == UIDrawer.MenuType.None && !ContextMenu.IsOpen;
			string chipName = canDisplay ? requestedChipName : null;
			requestedChipName = null;

			if (chipName != activeChipName)
			{
				activeChipName = chipName;
				hoverStartTime = Time.time;
			}

			float opacity = Mathf.Clamp((Time.time - hoverStartTime - delay) / fadeDuration, 0, 1);
			if (chipName == null || opacity <= 0) return;
			if (!Project.ActiveProject.chipLibrary.TryGetChipDescription(chipName, out ChipDescription description)) return;

			string text = ChipTypeHelper.GetSummary(description.ChipType);
			if (!string.IsNullOrEmpty(text)) MenuHelper.DrawTooltip(text, pos, anchor, opacity);
		}
	}
}
