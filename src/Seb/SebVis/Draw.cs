using System;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.SebText.Loader;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.SebText.Renderer;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.ShapeTypes;

namespace DigitalLogicSimEvoMod.Seb.SebVis
{
	// (Partial) Draw class: contains the public drawing functions
	public static partial class Draw
	{
		// Start a new layer. Within each layer, shapes are drawn first, followed by images, and then text.
		// So, if shapes need to appear on top of some images or text, a new layer must be started.
		public static void StartLayer(Vector2 offset, float scale, bool useScreenSpace)
		{
			LayerInfo layerInfo = new(offset, scale, useScreenSpace);
			shapeDrawer.StartNewLayer(layerInfo);
			imageDrawer.StartNewLayer(layerInfo);
			textDrawer.StartNewLayer(layerInfo);
			layers.Push(layerInfo);
		}

		public static MaskScope BeginMaskScope(Vector2 maskBoundsMin, Vector2 maskBoundsMax)
		{
			MaskScope maskScope = maskScopes.CreateScope();
			maskScope.Init(maskBoundsMin, maskBoundsMax);
			return maskScope;
		}

		public static (Vector2 min, Vector2 max) GetActiveMaskMinMax() => (activeMaskMin, activeMaskMax);
		// ------ Core Draw Functions ------

		public static void Text(FontType font, string text, float fontSize, Vector2 pos, Anchor anchor, Color col, float lineSpacing = 1)
		{
			if (fontSize <= 0 || col.a == 0 || string.IsNullOrEmpty(text)) return;

			FontData fontData = defaultFontsData[(int)font];
			TextDrawData data = new(fontData, text, fontSize, lineSpacing, pos, anchor, col, activeMaskMin, activeMaskMax);
			textDrawer.AddToLayer(data);
		}

		// Draw text rotated clockwise by the given number of quarter turns (with one, it reads from top to bottom). The rotation is around the given position, and the anchor refers to the
		// text before being rotated: with a left anchor, for example, the text always starts at the given position.
		public static void TextRotated(FontType font, string text, float fontSize, Vector2 pos, Anchor anchor, Color col, int quarterTurns)
		{
			if (fontSize <= 0 || col.a == 0 || string.IsNullOrEmpty(text)) return;

			FontData fontData = defaultFontsData[(int)font];
			TextDrawData data = new(fontData, text, fontSize, 1, pos, anchor, col, activeMaskMin, activeMaskMax, quarterTurns);
			textDrawer.AddToLayer(data);
		}

		public static void Text(FontType font, char[] text, int textLength, float fontSize, Vector2 pos, Anchor anchor, Color col, float lineSpacing = 1)
		{
			if (fontSize <= 0 || col.a == 0 || text == null || text.Length == 0 || textLength == 0) return;

			FontData fontData = defaultFontsData[(int)font];
			TextDrawData data = new(fontData, text, textLength, fontSize, lineSpacing, pos, anchor, col, activeMaskMin, activeMaskMax);
			textDrawer.AddToLayer(data);
		}

		public static void Triangle(Vector2 a, Vector2 b, Vector2 c, Color col)
		{
			if (col.a == 0) return;

			ShapeData data = ShapeData.CreateTriangle(a, b, c, col);
			shapeDrawer.AddToLayer(data);
		}

		public static void Diamond(Vector2 pos, Vector2 size, Color col)
		{
			if (size.x == 0 || size.y == 0 || col.a == 0) return;

			ShapeData data = ShapeData.CreateDiamond(pos, size, col, activeMaskMin, activeMaskMax);
			shapeDrawer.AddToLayer(data);
		}

		public static void SatValQuad(Vector2 centre, Vector2 size, float hue)
		{
			if (size.x == 0 || size.y == 0) return;

			ShapeData data = ShapeData.CreateSatVal(centre, size, hue, activeMaskMin, activeMaskMax);
			shapeDrawer.AddToLayer(data);
		}

		public static void HueQuad(Vector2 centre, Vector2 size)
		{
			if (size.x == 0 || size.y == 0) return;

			ShapeData data = ShapeData.CreateHueQuad(centre, size, activeMaskMin, activeMaskMax);
			shapeDrawer.AddToLayer(data);
		}

		public static void Point(Vector2 centre, float radius, Color col)
		{
			if (radius == 0 || col.a == 0) return;

			ShapeData data = ShapeData.CreatePoint(centre, Vector2.one * radius, col, activeMaskMin, activeMaskMax);
			shapeDrawer.AddToLayer(data);
		}

		public static void Quad(Vector2 centre, Vector2 size, Color col)
		{
			if (size.x == 0 || size.y == 0 || col.a == 0) return;

			ShapeData data = ShapeData.CreateQuad(centre, size, col, activeMaskMin, activeMaskMax);
			shapeDrawer.AddToLayer(data);
		}

		// Width is determined by the aspect ratio of the image. Note: masks are not supported.
		public static void Image(ImageType image, Vector2 centre, float height)
		{
			if (height <= 0) return;

			imageDrawer.AddToLayer(new ImageDrawData(image, centre, height));
		}

		public static void Line(Vector2 a, Vector2 b, float thickness, Color col, float t = 1)
		{
			if (thickness == 0 || t == 0 || a == b || col.a == 0) return;

			if (t < 1) b = Vector2.Lerp(a, b, t);
			ShapeData data = ShapeData.CreateLine(a, b, thickness, col, activeMaskMin, activeMaskMax);
			shapeDrawer.AddToLayer(data);
		}

		// ------ Composite Draw Functions ------

		public static void LinePath(Vector2[] points, float thickness, Color col, float animT = 1)
		{
			if (col.a == 0 || thickness == 0 || animT <= 0) return;

			float totalLength = 0;
			for (int i = 0; i < points.Length - 1; i++)
			{
				totalLength += Vector2.Distance(points[i], points[i + 1]);
			}

			float drawLength = totalLength * animT;
			float lengthDrawn = 0;

			for (int i = 0; i < points.Length - 1; i++)
			{
				bool exit = false;
				float segLength = Vector2.Distance(points[i], points[i + 1]);
				if (lengthDrawn + segLength > drawLength)
				{
					segLength = drawLength - lengthDrawn;
					exit = true;
				}

				Vector2 a = points[i];
				Vector2 b = points[i + 1];
				b = a + (b - a).normalized * segLength;
				Line(a, b, thickness, col);
				lengthDrawn += segLength;
				if (exit)
				{
					break;
				}
			}
		}


		public static void QuadOutline(Vector2 centre, Vector2 size, float thickness, Color col)
		{
			Vector2 bottomLeft = centre - size / 2;
			Vector2 topRight = centre + size / 2;
			Vector2 topLeft = new(bottomLeft.x, topRight.y);
			Vector2 bottomRight = new(topRight.x, bottomLeft.y);

			Line(bottomLeft, topLeft, thickness, col);
			Line(topLeft, topRight, thickness, col);
			Line(topRight, bottomRight, thickness, col);
			Line(bottomRight, bottomLeft, thickness, col);
		}

		// ------ Bounds ------
		public static Vector2 CalculateTextBoundsSize(ReadOnlySpan<char> text, float fontSize, FontType font, float lineSpacing = 1) => CalculateTextBounds(text, font, fontSize, Vector2.zero, Anchor.Centre, lineSpacing).Size;

		public static TextRenderer.BoundingBox CalculateTextBounds(ReadOnlySpan<char> text, FontType font, float fontSize, Vector2 pos, Anchor anchor, float lineSpacing = 1)
		{
			FontData fontData = defaultFontsData[(int)font];
			return TextRenderer.CalculateWorldBounds(text, fontData, new TextRenderer.LayoutSettings(fontSize, lineSpacing, 1, 1), pos, anchor);
		}

		public static bool IsPointInsideActiveMask(Vector2 p)
		{
			if (maskScopes.TryGetCurrentScope(out MaskScope mask))
			{
				return p.x >= mask.boundsMin.x && p.x <= mask.boundsMax.x && p.y >= mask.boundsMin.y && p.y <= mask.boundsMax.y;
			}

			return true;
		}

		// ------ Reserve and Modify Functions ------

		public static ID ReserveQuad()
		{
			shapeDrawer.AddToLayer(ShapeData.CreateQuad(Vector2.zero, Vector2.zero, Color.clear, activeMaskMin, activeMaskMax));
			return new ID(shapeDrawer.CurrDrawDataIndex);
		}

		public static void ModifyQuad(ID id, Vector2 centre, Vector2 size, Color col)
		{
			shapeDrawer.allDrawData[id.index] = ShapeData.CreateQuad(centre, size, col, activeMaskMin, activeMaskMax);
		}

		public readonly struct ID
		{
			public readonly int index;

			public ID(int index)
			{
				this.index = index;
			}
		}

		// ------ Internal Draw Functions ------
	}
}