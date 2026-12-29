using System;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.ShapeTypes;
using Microsoft.Xna.Framework.Graphics;
using Vector4 = Microsoft.Xna.Framework.Vector4;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering
{
	public class ShapeDrawer : Drawer<ShapeData>
	{
		readonly QuadBatch<ShapeVertex> batch;
		readonly Effect effect;

		public ShapeDrawer(GraphicsDevice device)
		{
			batch = new QuadBatch<ShapeVertex>(device);
			effect = GlslEffect.Create(device, "Shape", ShapeVertex.Declaration, ShapeVertex.AttributeNames);
		}

		protected override void DrawLayer(int startIndex, int count, Draw.LayerInfo layerInfo)
		{
			LayerTransform transform = new(layerInfo);

			for (int i = startIndex; i < startIndex + count; i++)
			{
				AddShape(allDrawData[i], transform, layerInfo.useScreenSpace);
			}

			batch.Flush(effect);
		}

		void AddShape(in ShapeData shape, in LayerTransform transform, bool screenSpace)
		{
			ShapeType type = (ShapeType)shape.type;
			float texelSize = transform.TexelSize;

			// currently disabling AA for screenspace quads due to it causing annoying slivers between elements (todo: fix?)
			bool useAntialiasing = !screenSpace || type != ShapeType.Quad;
			float aaPadding = useAntialiasing ? texelSize * 2 : 0; // shapes must be slightly expanded for anti-aliasing

			Vector2 centre = transform.ToWorld(shape.a);
			Vector2 axisX = Vector2.right; // offset from left to right side of quad
			Vector2 axisY = Vector2.up; // offset from bottom to top side of quad
			Vector2 localSize = Vector2.zero;
			Vector2 sizeData = Vector2.zero;
			Vector4 endPoints = Vector4.Zero;
			Vector4 col = new(shape.col.r, shape.col.g, shape.col.b, shape.col.a);

			switch (type)
			{
				case ShapeType.Line:
					{
						Vector2 a = centre;
						Vector2 b = transform.ToWorld(shape.b);
						centre = (a + b) * 0.5f;

						Vector2 delta = b - a;
						float length = delta.magnitude;
						if (length == 0) return;

						// Quad needs to be extended by thickness to allow for rounded endpoints
						float thickness = MathF.Abs(shape.c * transform.Scale);
						Vector2 dir = delta / length;
						axisX = dir * (length + thickness * 2 + aaPadding);
						axisY = new Vector2(-dir.y, dir.x) * (thickness * 2 + aaPadding);

						sizeData = new Vector2(length, thickness);
						endPoints = new Vector4(a.x, a.y, b.x, b.y);
						break;
					}
				case ShapeType.Point:
				case ShapeType.PointOutline:
					{
						Vector2 radius = shape.b * transform.Scale;
						localSize = radius * 2 + Vector2.one * aaPadding;
						// for outline: inner radius (as value between 0 and 1)
						sizeData = type == ShapeType.PointOutline ? new Vector2(shape.c, 0) : radius;
						break;
					}
				case ShapeType.Quad:
				case ShapeType.SatVal:
				case ShapeType.HueQuad:
					{
						sizeData = shape.b * transform.Scale;
						localSize = sizeData + Vector2.one * aaPadding;
						if (type == ShapeType.SatVal) col.X = shape.c; // store hue
						break;
					}
				case ShapeType.Diamond:
					{
						sizeData = shape.b * transform.Scale;
						localSize = sizeData;
						break;
					}
			}

			if (type != ShapeType.Line)
			{
				axisX = new Vector2(localSize.x, 0);
				axisY = new Vector2(0, localSize.y);
			}

			Vector4 mask = transform.MaskToWorld(shape.maskMin, shape.maskMax);
			float invTexelSize = useAntialiasing ? 1 / texelSize : 0;
			Span<ShapeVertex> quad = batch.AddQuad();

			for (int i = 0; i < 4; i++)
			{
				float u = i & 1;
				float v = 1 - (i >> 1);
				Vector2 local = new((u - 0.5f) * localSize.x, (v - 0.5f) * localSize.y);
				Vector2 world;

				if (type == ShapeType.Triangle)
				{
					// (one of the two triangles in the quad is made to be degenerate)
					world = i switch
					{
						0 => transform.ToWorld(shape.b),
						2 => centre,
						_ => transform.ToWorld(shape.triangleC)
					};
				}
				else world = centre + axisX * (u - 0.5f) + axisY * (v - 0.5f);

				Vector2 clip = transform.WorldToClip(world);

				quad[i] = new ShapeVertex
				{
					position = new Vector4(clip.x, clip.y, shape.type, invTexelSize),
					col = col,
					uvSize = new Vector4(u, v, sizeData.x, sizeData.y),
					pos = new Vector4(world.x, world.y, local.x, local.y),
					endPoints = endPoints,
					mask = mask
				};
			}
		}

		public override void Release()
		{
			base.Release();
			effect.Dispose();
		}
	}
}
