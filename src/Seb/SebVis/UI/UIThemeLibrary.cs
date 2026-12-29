using System;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal;

namespace DigitalLogicSimEvoMod.Seb.SebVis.UI
{
	public static class UIThemeLibrary
	{
		public const float FontSizeSmall = 1;
		public const float FontSizeMedium = 1.5f;
		public const float FontSizeLarge = 2;
		public const float FontSizeVeryLarge = 3;
		public const float FontSizeButton = FontSizeMedium;

		public const FontType DefaultFont = FontType.JetbrainsMonoBold;
		public const float FontSizeDefault = FontSizeMedium;

		public static readonly Vector2 PaddingScaleButton = new(1.2f, 1.5f);

		static readonly ThemeCols red = new(MakeCol(207, 101, 101), MakeCol(243, 168, 168), MakeCol(180, 90, 90), MakeCol(160, 130, 130));
		static readonly ThemeCols blue = new(MakeCol(101, 101, 207), MakeCol(168, 168, 243), MakeCol(90, 90, 180), MakeCol(130, 130, 160));

		public static readonly ButtonTheme RedTheme_Button = CreateButtonTheme(red);

		static ButtonTheme CreateButtonTheme(ThemeCols cols) =>
			new()
			{
				font = DefaultFont,
				fontSize = FontSizeDefault,
				textCols = new ButtonTheme.StateCols(Color.white, Color.white, Color.white, ColHelper.Brighten(cols.Inactive, 0.1f)),
				buttonCols = new ButtonTheme.StateCols(cols.Base, cols.AccentBright, cols.AccentDark, cols.Inactive),
				paddingScale = PaddingScaleButton
			};

		static Color MakeCol(int r, int g, int b)
		{
			const float scale = 1 / 255f;
			return new Color(r * scale, g * scale, b * scale);
		}

		readonly struct ThemeCols
		{
			public readonly Color Base;
			public readonly Color AccentBright;
			public readonly Color AccentDark;
			public readonly Color Inactive;

			public ThemeCols(Color baseCol, Color accentBright, Color accentDark, Color inactive)
			{
				Base = baseCol;
				AccentBright = accentBright;
				AccentDark = accentDark;
				Inactive = inactive;
			}
		}
	}
}