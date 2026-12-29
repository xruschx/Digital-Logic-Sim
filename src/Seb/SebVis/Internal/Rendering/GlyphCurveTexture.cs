using System.Collections.Generic;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.SebText.Loader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Debug = DigitalLogicSimEvoMod.Engine.Debug;
using Vector2 = DigitalLogicSimEvoMod.Engine.Vector2;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering
{
	// Stores the bezier curves of all glyphs used so far in a floating point texture, so that they can be read by the text shader.
	// Positions are in em units, relative to the centre of the glyph.
#pragma warning disable CA1001 // The texture is disposed by the owner (see TextDrawer.Release)
	public class GlyphCurveTexture
#pragma warning restore CA1001
	{
		// Note: size must match definition in Text.frag
		const int Width = 1024;
		const int Height = 512;
		const int TexelsPerCurve = 2;
		const int MaxCurves = Width * Height / TexelsPerCurve;

		public readonly Texture2D Texture;

		readonly Vector4[] texels = new Vector4[Width * Height];
		readonly Dictionary<Glyph, CurveRange> glyphLookup = [];
		int numCurves;
		int numCurvesUploaded;

		public GlyphCurveTexture(GraphicsDevice device)
		{
			Texture = new Texture2D(device, Width, Height, false, SurfaceFormat.Vector4);
			Texture.SetData(texels);
		}

		public CurveRange GetOrAdd(Glyph glyph)
		{
			if (!glyphLookup.TryGetValue(glyph, out CurveRange range))
			{
				range = Add(glyph);
				glyphLookup.Add(glyph, range);
			}

			return range;
		}

		CurveRange Add(Glyph glyph)
		{
			int startIndex = numCurves;
			int count = 0;

			// Contours are paths of connected quadratic bezier curves: the last point of each curve is the first point of the next.
			foreach (Vector2[] contour in glyph.Contours) count += (contour.Length - 1) / 2;

			if (startIndex + count > MaxCurves)
			{
				Debug.LogError("Out of space for glyph data");
				return new CurveRange(0, 0);
			}

			foreach (Vector2[] contour in glyph.Contours)
			{
				for (int i = 0; i + 2 < contour.Length; i += 2)
				{
					Vector2 p0 = contour[i] - glyph.Centre;
					Vector2 p1 = contour[i + 1] - glyph.Centre;
					Vector2 p2 = contour[i + 2] - glyph.Centre;
					texels[numCurves * TexelsPerCurve + 0] = new Vector4(p0.x, p0.y, p1.x, p1.y);
					texels[numCurves * TexelsPerCurve + 1] = new Vector4(p2.x, p2.y, 0, 0);
					numCurves++;
				}
			}

			return new CurveRange(startIndex, count);
		}

		// Upload rows containing newly added glyphs to the GPU
		public void ApplyChanges()
		{
			if (numCurves == numCurvesUploaded) return;

			int firstRow = numCurvesUploaded * TexelsPerCurve / Width;
			int lastRow = (numCurves * TexelsPerCurve - 1) / Width;
			int numRows = lastRow - firstRow + 1;
			Texture.SetData(0, new Rectangle(0, firstRow, Width, numRows), texels, firstRow * Width, numRows * Width);
			numCurvesUploaded = numCurves;
		}

		public readonly struct CurveRange
		{
			public readonly int StartIndex;
			public readonly int Count;

			public CurveRange(int startIndex, int count)
			{
				StartIndex = startIndex;
				Count = count;
			}
		}
	}
}
