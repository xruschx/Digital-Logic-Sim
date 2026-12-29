using System;
using System.Collections.Generic;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering
{
	// Holds draw data that is submitted over the course of a frame, organized into layers
	public abstract class Drawer<T> where T : struct
	{
		public readonly List<T> allDrawData = [];
		readonly List<Draw.LayerInfo> layers = [];
		readonly List<int> layerSizes = [];
		int layerDrawIndex;
		int startIndex;

		public int CurrDrawDataIndex => allDrawData.Count - 1;

		public void BeginFrame()
		{
			allDrawData.Clear();
			layers.Clear();
			layerSizes.Clear();
			BeginRender();
		}

		public void StartNewLayer(Draw.LayerInfo layerInfo)
		{
			layers.Add(layerInfo);
			layerSizes.Add(0);
		}

		public void AddToLayer(T drawData)
		{
			if (layers.Count == 0) throw new InvalidOperationException("Layer has not yet been started.");
			layerSizes[^1]++;
			allDrawData.Add(drawData);
		}

		public void AddToLayer(T[] drawData)
		{
			if (layers.Count == 0) throw new InvalidOperationException("Layer has not yet been started.");
			layerSizes[^1] += drawData.Length;
			allDrawData.AddRange(drawData);
		}

		// Go back to first layer
		public void BeginRender()
		{
			layerDrawIndex = 0;
			startIndex = 0;
		}

		public void DrawNextLayer()
		{
			int count = layerSizes[layerDrawIndex];
			if (count > 0) DrawLayer(startIndex, count, layers[layerDrawIndex]);
			layerDrawIndex++;
			startIndex += count;
		}

		protected abstract void DrawLayer(int startIndex, int count, Draw.LayerInfo layerInfo);

		public virtual void Release()
		{
		}
	}
}
