using System;
using System.IO;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.ShapeTypes;
using Microsoft.Xna.Framework.Graphics;
using Color = Microsoft.Xna.Framework.Color;
using Vector4 = Microsoft.Xna.Framework.Vector4;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering
{
	public class ImageDrawer : Drawer<ImageDrawData>
	{
		const string textureName = "ps_image";
		readonly QuadBatch<ImageVertex> batch;
		readonly Effect effect;
		readonly Texture2D[] textures;

		public ImageDrawer(GraphicsDevice device)
		{
			batch = new QuadBatch<ImageVertex>(device);
			effect = GlslEffect.Create(device, "Image", ImageVertex.Declaration, ImageVertex.AttributeNames, textureName);

			ImageType[] images = Enum.GetValues<ImageType>();
			textures = new Texture2D[images.Length];
			foreach (ImageType image in images) textures[(int)image] = LoadTexture(device, image);
		}

		protected override void DrawLayer(int startIndex, int count, Draw.LayerInfo layerInfo)
		{
			LayerTransform transform = new(layerInfo);

			for (int i = startIndex; i < startIndex + count; i++)
			{
				ImageType image = allDrawData[i].image;
				AddImage(allDrawData[i], transform);

				bool isLastInBatch = i == startIndex + count - 1 || allDrawData[i + 1].image != image;
				if (!isLastInBatch) continue;

				effect.Parameters[textureName].SetValue(textures[(int)image]);
				batch.Flush(effect, BlendState.AlphaBlend, SamplerState.LinearClamp);
			}
		}

		void AddImage(in ImageDrawData data, in LayerTransform transform)
		{
			Texture2D texture = textures[(int)data.image];
			Vector2 centre = transform.ToWorld(data.centre);
			Vector2 size = new Vector2(data.height * texture.Width / texture.Height, data.height) * transform.Scale;
			Span<ImageVertex> quad = batch.AddQuad();

			for (int i = 0; i < 4; i++)
			{
				float u = i & 1;
				float v = i >> 1; // (first row of the texture is at the top)
				Vector2 clip = transform.WorldToClip(centre + new Vector2((u - 0.5f) * size.x, (0.5f - v) * size.y));
				quad[i] = new ImageVertex { position = new Vector4(clip.x, clip.y, u, v) };
			}
		}

		static Texture2D LoadTexture(GraphicsDevice device, ImageType image)
		{
			string resourceName = $"Images/{image}.png";
			using Stream stream = typeof(ImageDrawer).Assembly.GetManifestResourceStream(resourceName);
			if (stream == null) throw new FileNotFoundException("Image not found: " + resourceName);

			// Alpha is premultiplied to avoid dark edges, since transparent pixels don't have a meaningful colour
			using Texture2D source = Texture2D.FromStream(device, stream, DefaultColorProcessors.PremultiplyAlpha);
			int width = source.Width;
			int height = source.Height;
			Color[] pixels = new Color[width * height];
			source.GetData(pixels);

			// Create mipmaps so that the image looks smooth when displayed at a small size
			Texture2D texture = new(device, width, height, true, SurfaceFormat.Color);
			texture.SetData(0, null, pixels, 0, pixels.Length);

			for (int level = 1; level < texture.LevelCount; level++)
			{
				pixels = Downscale(pixels, ref width, ref height);
				texture.SetData(level, null, pixels, 0, pixels.Length);
			}

			return texture;
		}

		// Halve the size of the image
		static Color[] Downscale(Color[] source, ref int width, ref int height)
		{
			int sourceWidth = width;
			int sourceHeight = height;
			width = Math.Max(1, width / 2);
			height = Math.Max(1, height / 2);
			Color[] result = new Color[width * height];

			for (int y = 0; y < height; y++)
			{
				int rowA = y * 2 * sourceWidth;
				int rowB = Math.Min(y * 2 + 1, sourceHeight - 1) * sourceWidth;

				for (int x = 0; x < width; x++)
				{
					int xA = x * 2;
					int xB = Math.Min(x * 2 + 1, sourceWidth - 1);
					Color a = source[rowA + xA], b = source[rowA + xB], c = source[rowB + xA], d = source[rowB + xB];
					result[y * width + x] = new Color((a.R + b.R + c.R + d.R + 2) / 4, (a.G + b.G + c.G + d.G + 2) / 4, (a.B + b.B + c.B + d.B + 2) / 4, (a.A + b.A + c.A + d.A + 2) / 4);
				}
			}

			return result;
		}

		public override void Release()
		{
			base.Release();
			effect.Dispose();
			foreach (Texture2D texture in textures) texture.Dispose();
		}
	}
}
