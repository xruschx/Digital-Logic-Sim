using System;
using System.Collections.Generic;
using System.IO;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering;
using DigitalLogicSimEvoMod.Seb.SebVis.Internal.SebText.Loader;
using DigitalLogicSimEvoMod.Seb.Types;
using Microsoft.Xna.Framework.Graphics;

namespace DigitalLogicSimEvoMod.Seb.SebVis
{
	// (Partial) Draw class: contains the management code
	public static partial class Draw
	{
		static ShapeDrawer shapeDrawer;
		static ImageDrawer imageDrawer;
		static TextDrawer textDrawer;
		static FontData[] defaultFontsData;

		static readonly Scope<MaskScope> maskScopes = new();
		static Vector2 activeMaskMin;
		static Vector2 activeMaskMax;

		static readonly Stack<LayerInfo> layers = new();

		// Must be called before drawing anything
		public static void Init(GraphicsDevice device)
		{
			Release();

			defaultFontsData ??= LoadDefaultFonts();
			shapeDrawer = new ShapeDrawer(device);
			imageDrawer = new ImageDrawer(device);
			textDrawer = new TextDrawer(device);

			// Set active mask to 'infinite' bounds. Note: dividing by 2 so that translating layer doesn't cause immediate over/underflow
			activeMaskMin = Vector2.one * float.MinValue / 2;
			activeMaskMax = Vector2.one * float.MaxValue / 2;
		}

		// Call at start of frame, before any draw functions
		public static void BeginFrame()
		{
			layers.Clear();
			shapeDrawer.BeginFrame();
			imageDrawer.BeginFrame();
			textDrawer.BeginFrame();
		}

		// Render everything that has been submitted since the start of the frame
		public static void Render()
		{
			shapeDrawer.BeginRender();
			imageDrawer.BeginRender();
			textDrawer.BeginRender();

			for (int i = 0; i < layers.Count; i++)
			{
				shapeDrawer.DrawNextLayer();
				imageDrawer.DrawNextLayer();
				textDrawer.DrawNextLayer();
			}
		}

		public static void Release()
		{
			shapeDrawer?.Release();
			imageDrawer?.Release();
			textDrawer?.Release();
			shapeDrawer = null;
			imageDrawer = null;
			textDrawer = null;
			layers.Clear();
		}

		static FontData[] LoadDefaultFonts()
		{
			FontData[] fonts = new FontData[FontMap.map.Length];
			HashSet<FontType> fontCoverageTest = new(Enum.GetValues<FontType>());

			foreach ((FontType font, string path) in FontMap.map)
			{
				string resourceName = $"{FontMap.FontFolderPath}/{path}.ttf";
				using Stream stream = typeof(Draw).Assembly.GetManifestResourceStream(resourceName);
				if (stream == null) throw new FileNotFoundException("Font not found: " + resourceName);

				using MemoryStream raw = new();
				stream.CopyTo(raw);
				fonts[(int)font] = FontParser.Parse(raw.ToArray());
				fontCoverageTest.Remove(font);
			}

			foreach (FontType f in fontCoverageTest)
			{
				Debug.LogError("Font not found in map: " + f);
			}

			return fonts;
		}

		public readonly struct LayerInfo
		{
			public readonly Vector2 offset;
			public readonly float scale;
			public readonly bool useScreenSpace;

			public LayerInfo(Vector2 offset, float scale, bool useScreenSpace)
			{
				this.offset = offset;
				this.scale = scale;
				this.useScreenSpace = useScreenSpace;
			}
		}


		public sealed class MaskScope : IDisposable
		{
			public Vector2 boundsMax;
			public Vector2 boundsMin;

			public void Dispose()
			{
				maskScopes.ExitScope();
				if (maskScopes.TryGetCurrentScope(out MaskScope parent))
				{
					activeMaskMin = parent.boundsMin;
					activeMaskMax = parent.boundsMax;
				}
				else
				{
					activeMaskMin = Vector2.one * float.MinValue;
					activeMaskMax = Vector2.one * float.MaxValue;
				}
			}

			public void Init(Vector2 min, Vector2 max)
			{
				boundsMin = activeMaskMin = min;
				boundsMax = activeMaskMax = max;
			}
		}
	}
}
