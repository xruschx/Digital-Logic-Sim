using System;
using System.Collections.Generic;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.SebText.Loader;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.SebText.Renderer.Helpers;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.SebText.Renderer
{
	// Calculates the bounds of text, and the positions of glyphs within it
	public static class TextRenderer
	{
		// Calculates the position of each glyph and adds it to the given list. Positions are relative to the returned origin.
		public static Vector2 LayoutText(ReadOnlySpan<char> text, FontData fontData, LayoutSettings settings, Vector2 pos, Anchor anchor, Color col, List<GlyphInstance> glyphs)
		{
			BoundingBox localBounds = CreateTextLayout(text, fontData, settings, col, glyphs);
			return CalculateWorldOffset(localBounds, fontData, pos, anchor, settings);
		}

		public static BoundingBox CalculateLocalBounds(ReadOnlySpan<char> text, FontData fontData, LayoutSettings settings) => CreateTextLayout(text, fontData, settings);

		// Note: bounding box does not respect layer offset or scale
		public static BoundingBox CalculateWorldBounds(ReadOnlySpan<char> text, FontData fontData, LayoutSettings settings, Vector2 pos, Anchor anchor)
		{
			BoundingBox local = CalculateLocalBounds(text, fontData, settings);
			Vector2 worldOffset = CalculateWorldOffset(local, fontData, pos, anchor, settings);
			return new BoundingBox(local.BoundsMin + worldOffset, local.BoundsMax + worldOffset);
		}

		static Vector2 CalculateWorldOffset(BoundingBox localBounds, FontData fontData, Vector2 pos, Anchor anchor, LayoutSettings settings)
		{
			Vector2 centre = localBounds.Centre;
			Vector2 size = localBounds.Size;
			float halfWidth = size.x / 2;
			float halfHeight = size.y / 2;

			return anchor switch
			{
				Anchor.Centre => pos - centre,
				Anchor.CentreLeft => pos - centre + Vector2.right * halfWidth,
				Anchor.CentreRight => pos - centre - Vector2.right * halfWidth,
				Anchor.CentreTop => pos - centre - Vector2.up * halfHeight,
				Anchor.CentreBottom => pos - centre + Vector2.up * halfHeight,
				Anchor.TopLeft => pos - centre + new Vector2(halfWidth, -halfHeight),
				Anchor.TopRight => pos - centre + new Vector2(-halfWidth, -halfHeight),
				Anchor.BottomLeft => pos - centre + size / 2,
				Anchor.BottomRight => pos - centre + new Vector2(-halfWidth, halfHeight),
				Anchor.TextCentreLeft => pos - new Vector2(centre.x, CalculateLocalBounds("M".AsSpan(), fontData, settings).Size.y / 2) + new Vector2(size.x, 0) / 2,
				Anchor.TextCentreRight => pos - new Vector2(centre.x, CalculateLocalBounds("M".AsSpan(), fontData, settings).Size.y / 2) - new Vector2(size.x, 0) / 2,
				Anchor.TextFirstLineCentre => pos - new Vector2(centre.x, CalculateLocalBounds("M".AsSpan(), fontData, settings).Size.y / 2),
				Anchor.TextCentre => pos - new Vector2(centre.x, centre.y),
				_ => pos
			};
		}

		static BoundingBox CreateTextLayout(ReadOnlySpan<char> text, FontData fontData, LayoutSettings settings) => CreateTextLayout(text, fontData, settings, Color.white, null);

		// Calculates positions of all glyphs and adds each to the supplied list.
		// Returns the local bounding box of the text (i.e. not transformed by anchor or world pos)
		// Note: list can be null if only care about bounding box.
		static BoundingBox CreateTextLayout(ReadOnlySpan<char> text, FontData fontData, LayoutSettings settings, Color textCol, List<GlyphInstance> glyphs)
		{
			Color currCol = textCol;
			Vector2 advanceEm = Vector2.zero;

			const float boundsMinX = 0;
			float boundsMaxX = boundsMinX;
			float boundsMinY = 0;
			float boundsMaxY = 0;

			for (int i = 0; i < text.Length; i++)
			{
				TextLayoutHelper.Info info = TextLayoutHelper.CalculateNextAdvance(text, i, fontData, settings, advanceEm);
				// Handle rich text chunks
				if (info.type is TextLayoutHelper.ChunkType.RichTextTag)
				{
					TextLayoutHelper.RichTextInfo richTextInfo = info.richTextInfo;
					i += richTextInfo.indexJump;

					if (richTextInfo.tagType is TextLayoutHelper.RichTextTagType.ColorBlockStart)
					{
						currCol = richTextInfo.richTextCol;
						continue;
					}
					else if (richTextInfo.tagType is TextLayoutHelper.RichTextTagType.ColorBlockEnd)
					{
						currCol = textCol;
						continue;
					}
				}

				Vector2 nextAdvanceEm = info.advance;
				boundsMaxX = Mathf.Max(boundsMaxX, nextAdvanceEm.x * settings.FontSize);

				if (info.type is TextLayoutHelper.ChunkType.Glyph)
				{
					Vector2 centre = (advanceEm + info.glyph.Centre) * settings.FontSize;
					Vector2 size = info.glyph.Size * settings.FontSize;
					boundsMinY = Mathf.Min(boundsMinY, centre.y - size.y / 2);
					boundsMaxY = Mathf.Max(boundsMaxY, centre.y + size.y / 2);

					glyphs?.Add(new GlyphInstance(info.glyph, centre, currCol));
				}

				advanceEm = nextAdvanceEm;
			}

			return new BoundingBox(new Vector2(boundsMinX, boundsMinY), new Vector2(boundsMaxX, boundsMaxY));
		}

		public readonly struct GlyphInstance
		{
			public readonly Glyph glyph;
			public readonly Vector2 centre;
			public readonly Color col;

			public GlyphInstance(Glyph glyph, Vector2 centre, Color col)
			{
				this.glyph = glyph;
				this.centre = centre;
				this.col = col;
			}
		}

		public readonly struct BoundingBox
		{
			public readonly Vector2 BoundsMin;
			public readonly Vector2 BoundsMax;

			public Vector2 Centre => (BoundsMin + BoundsMax) * 0.5f;
			public Vector2 Size => BoundsMax - BoundsMin;

			public BoundingBox(Vector2 boundsMin, Vector2 boundsMax)
			{
				BoundsMin = boundsMin;
				BoundsMax = boundsMax;
			}
		}

		[Serializable]
		public struct LayoutSettings : IEquatable<LayoutSettings>
		{
			public float FontSize;
			public float LineSpacing;
			public float LetterSpacing;
			public float WordSpacing;

			public LayoutSettings(float fontSize, float lineSpacing, float letterSpacing, float wordSpacing)
			{
				FontSize = fontSize;
				LineSpacing = lineSpacing;
				LetterSpacing = letterSpacing;
				WordSpacing = wordSpacing;
			}

			public readonly bool Equals(LayoutSettings other) => FontSize == other.FontSize && LineSpacing == other.LineSpacing && LetterSpacing == other.LetterSpacing && WordSpacing == other.WordSpacing;

			public readonly override bool Equals(object obj) => obj is LayoutSettings other && Equals(other);

			public readonly override int GetHashCode() => HashCode.Combine(FontSize, LineSpacing, LetterSpacing, WordSpacing);

			public static bool operator ==(LayoutSettings a, LayoutSettings b) => a.Equals(b);
			public static bool operator !=(LayoutSettings a, LayoutSettings b) => !a.Equals(b);

			public static LayoutSettings CreateDefault(float fontSize) => new(fontSize, 1, 1, 1);
		}
	}
}