using System;
using System.Collections.Generic;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.SebText.Renderer;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.ShapeTypes;
using Microsoft.Xna.Framework.Graphics;
using Vector4 = Microsoft.Xna.Framework.Vector4;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering
{
	public class TextDrawer : Drawer<TextDrawData>
	{
		readonly QuadBatch<TextVertex> batch;
		readonly GlyphCurveTexture curves;
		readonly Effect effect;
		readonly List<TextRenderer.GlyphInstance> glyphs = [];

		public TextDrawer(GraphicsDevice device)
		{
			const string textureName = "ps_curves";
			batch = new QuadBatch<TextVertex>(device);
			curves = new GlyphCurveTexture(device);
			effect = GlslEffect.Create(device, "Text", TextVertex.Declaration, TextVertex.AttributeNames, textureName);
			effect.Parameters[textureName].SetValue(curves.Texture);
		}

		protected override void DrawLayer(int startIndex, int count, Draw.LayerInfo layerInfo)
		{
			LayerTransform transform = new(layerInfo);

			for (int i = startIndex; i < startIndex + count; i++)
			{
				AddText(allDrawData[i], transform);
			}

			curves.ApplyChanges();
			batch.Flush(effect);
		}

		void AddText(in TextDrawData data, in LayerTransform transform)
		{
			ReadOnlySpan<char> text = data.useCharArray ? data.charArray.AsSpan(0, data.textLength) : data.text.AsSpan();
			TextRenderer.LayoutSettings settings = new(data.fontSize, data.lineSpacing, 1, 1);

			glyphs.Clear();
			Vector2 origin = TextRenderer.LayoutText(text, data.fontData, settings, data.pos, data.anchor, data.col, glyphs);

			Vector4 mask = transform.MaskToWorld(data.maskMin, data.maskMax);
			float fontSize = data.fontSize * transform.Scale;
			float pixelSizeEm = transform.TexelSize / fontSize;
			Vector2 padding = Vector2.one * (pixelSizeEm * 2); // expand by one pixel on each side for anti-aliasing

			foreach (TextRenderer.GlyphInstance instance in glyphs)
			{
				GlyphCurveTexture.CurveRange range = curves.GetOrAdd(instance.glyph);
				if (range.Count == 0) continue;

				Vector2 offsetFromPos = Maths.RotateClockwise(origin + instance.centre - data.pos, data.quarterTurns);
				Vector2 centre = transform.ToWorld(data.pos + offsetFromPos);
				Vector2 sizeEm = instance.glyph.Size + padding;
				Vector4 col = new(instance.col.r, instance.col.g, instance.col.b, instance.col.a);
				Vector4 curveData = new(range.StartIndex, range.Count, 0, 0);
				Span<TextVertex> quad = batch.AddQuad();

				for (int i = 0; i < 4; i++)
				{
					float u = i & 1;
					float v = 1 - (i >> 1);
					Vector2 localEm = new((u - 0.5f) * sizeEm.x, (v - 0.5f) * sizeEm.y);
					Vector2 world = centre + Maths.RotateClockwise(localEm, data.quarterTurns) * fontSize;
					Vector2 clip = transform.WorldToClip(world);

					quad[i] = new TextVertex
					{
						position = new Vector4(clip.x, clip.y, world.x, world.y),
						col = col,
						glyphPos = new Vector4(localEm.x, localEm.y, pixelSizeEm, 0),
						mask = mask,
						curves = curveData
					};
				}
			}
		}

		public override void Release()
		{
			base.Release();
			effect.Dispose();
			curves.Texture.Dispose();
		}
	}
}
