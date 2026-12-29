using DigitalLogicSimEvoMod.Interaction;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	public static class ViewedChipsBar
	{
		const float pad = 0.75f;

		public static void DrawViewedChipsBanner(Project project, bool simPausedBannerIsActive)
		{
			Vector2 topLeft = Seb.SebVis.UI.UI.TopLeft;
			if (simPausedBannerIsActive) topLeft += Vector2.down * InfoBarHeight;

			Seb.SebVis.UI.UI.DrawPanel(topLeft, new Vector2(Seb.SebVis.UI.UI.Width, InfoBarHeight), ActiveUITheme.InfoBarCol, Anchor.TopLeft);


			Vector2 pos = new(pad, topLeft.y - InfoBarHeight / 2);
			Seb.SebVis.UI.UI.DrawText(project.viewedChipsString, ActiveUITheme.FontBold, ActiveUITheme.ButtonTheme.fontSize, pos, Anchor.TextCentreLeft, Color.white);

			// Back button
			Vector2 buttonSize = new(8, InfoBarHeight - pad);
			Vector2 buttonCentreRight = new(Seb.SebVis.UI.UI.Width - pad, pos.y);
			bool backButtonPressed = Seb.SebVis.UI.UI.Button("Back", ActiveUITheme.ChipButton, buttonCentreRight, buttonSize, true, false, false, Anchor.CentreRight);

			if (backButtonPressed || KeyboardShortcuts.CancelShortcutTriggered)
			{
				project.ReturnToPreviousViewedChip();
			}
		}
	}
}