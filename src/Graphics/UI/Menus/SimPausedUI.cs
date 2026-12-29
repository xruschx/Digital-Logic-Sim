using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis;
using DigitalLogicSimEvoMod.Seb.Types;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	public static class SimPausedUI
	{
		static int stepCountPrev;
		static string stepString;

		public static void DrawPausedBanner()
		{
			Seb.SebVis.UI.UI.DrawPanel(Seb.SebVis.UI.UI.TopLeft, new Vector2(Seb.SebVis.UI.UI.Width, InfoBarHeight), ActiveUITheme.InfoBarCol, Anchor.TopLeft);
			Bounds2D panelBounds = Seb.SebVis.UI.UI.PrevBounds;

			Seb.SebVis.UI.UI.DrawText("Simulation Paused <color=#886600ff>(press space to advance one step)", MenuHelper.Theme.FontBold, MenuHelper.Theme.FontSizeRegular, panelBounds.Centre, Anchor.TextCentre, Color.yellow);

			if (stepCountPrev != Project.ActiveProject.simPausedSingleStepCounter || string.IsNullOrEmpty(stepString))
			{
				stepCountPrev = Project.ActiveProject.simPausedSingleStepCounter;
				stepString = Project.ActiveProject.simPausedSingleStepCounter + "";
			}

			Vector2 frameLabelPos = panelBounds.CentreRight + Vector2.left * 1;
			Seb.SebVis.UI.UI.DrawText(stepString, ActiveUITheme.FontBold, ActiveUITheme.FontSizeRegular, frameLabelPos, Anchor.TextCentreRight, Color.white * 0.8f);
		}
	}
}