using Seb.Engine;
using Seb.Vis.Text.FontLoading;

namespace Seb.Vis.Internal
{
	public readonly struct TextDrawData
	{
		public readonly FontData fontData;

		public readonly string text;
		public readonly char[] charArray;
		public readonly bool useCharArray;
		public readonly int textLength;

		public readonly float fontSize;
		public readonly float lineSpacing;
		public readonly Vector2 pos;
		public readonly Anchor anchor;
		public readonly Color col;
		public readonly Vector2 maskMin;
		public readonly Vector2 maskMax;
		public readonly bool isVertical; // rotated clockwise by 90 degrees around pos

		public TextDrawData(FontData fontData, string text, float fontSize, float lineSpacing, Vector2 pos, Anchor anchor, Color col, Vector2 maskMin, Vector2 maskMax, bool isVertical = false)
		{
			this.text = text;
			charArray = null;
			useCharArray = false;
			textLength = text.Length;
			this.isVertical = isVertical;

			this.fontData = fontData;
			this.fontSize = fontSize;
			this.lineSpacing = lineSpacing;
			this.pos = pos;
			this.anchor = anchor;
			this.col = col;
			this.maskMin = maskMin;
			this.maskMax = maskMax;
		}

		public TextDrawData(FontData fontData, char[] text, int textLength, float fontSize, float lineSpacing, Vector2 pos, Anchor anchor, Color col, Vector2 maskMin, Vector2 maskMax)
		{
			this.text = string.Empty;
			charArray = text;
			useCharArray = true;
			this.textLength = textLength;
			isVertical = false;

			this.fontData = fontData;
			this.fontSize = fontSize;
			this.lineSpacing = lineSpacing;
			this.pos = pos;
			this.anchor = anchor;
			this.col = col;
			this.maskMin = maskMin;
			this.maskMax = maskMax;
		}
	}
}