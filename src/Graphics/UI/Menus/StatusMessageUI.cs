using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	// Short message that is displayed for a moment above the bottom bar
	public static class StatusMessageUI
	{
		const float DisplayDuration = 2;
		const float ErrorDisplayDuration = 6;
		const float Height = 2.5f;
		const float Pad = 1;

		static string message;
		static Color colour;
		static float hideTime;

		public static void Show(string text) => Show(text, Color.white, DisplayDuration);

		public static void ShowError(string text) => Show(text, Color.yellow, ErrorDisplayDuration);

		static void Show(string text, Color textColour, float duration)
		{
			message = text;
			colour = textColour;
			hideTime = Time.time + duration;
		}

		public static void Draw()
		{
			if (string.IsNullOrEmpty(message) || Time.time > hideTime) return;

			float textWidth = Seb.SebVis.UI.UI.CalculateTextSize(message, ActiveUITheme.FontSizeRegular, ActiveUITheme.FontBold).x;
			Vector2 centre = new((Seb.SebVis.UI.UI.Width - SidebarUI.Width) / 2, BottomBarUI.Height + Pad + Height / 2);

			Seb.SebVis.UI.UI.DrawPanel(centre, new Vector2(textWidth + Pad * 2, Height), ActiveUITheme.InfoBarCol);
			Seb.SebVis.UI.UI.DrawText(message, ActiveUITheme.FontBold, ActiveUITheme.FontSizeRegular, centre, Anchor.TextCentre, colour);
		}

		public static void Reset() => message = null;
	}
}
