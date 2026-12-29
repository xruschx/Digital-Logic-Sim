using System;
using DigitalLogicSimEvoMod.Engine;
using Vector4 = Microsoft.Xna.Framework.Vector4;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering
{
	// Transforms from the space in which a layer's shapes and text are defined to world-space (or screen-space), and from there to clip-space
	public readonly struct LayerTransform
	{
		public readonly Vector2 Offset;
		public readonly float Scale;
		// Size of a pixel in world units. For layers in screen-space, coordinates are given directly in pixels, so this is just 1.
		public readonly float TexelSize;

		readonly Vector2 clipScale;
		readonly Vector2 clipOffset;

		public LayerTransform(Draw.LayerInfo layer)
		{
			Offset = layer.offset;
			Scale = layer.scale;

			if (layer.useScreenSpace)
			{
				TexelSize = 1;
				clipScale = new Vector2(2f / Screen.width, 2f / Screen.height);
				clipOffset = -Vector2.one;
			}
			else
			{
				Camera cam = Camera.main;
				TexelSize = cam.WorldUnitsPerPixel;
				clipScale = new Vector2(2f / (Screen.width * TexelSize), 2f / (Screen.height * TexelSize));
				clipOffset = -cam.position * clipScale;
			}
		}

		public Vector2 ToWorld(Vector2 p) => p * Scale + Offset;
		public Vector2 WorldToClip(Vector2 p) => p * clipScale + clipOffset;

		public Vector4 MaskToWorld(Vector2 min, Vector2 max)
		{
			Vector2 a = ToWorld(min);
			Vector2 b = ToWorld(max);
			return new Vector4(ClampMask(a.x), ClampMask(a.y), ClampMask(b.x), ClampMask(b.y));
		}

		// Unmasked elements have infinitely large mask bounds, which must be made finite to avoid ending up with NaNs from vertex interpolation
		static float ClampMask(float v) => Math.Clamp(v, -1e15f, 1e15f);
	}
}
