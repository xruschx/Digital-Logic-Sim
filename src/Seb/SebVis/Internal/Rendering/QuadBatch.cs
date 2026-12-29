using System;
using Microsoft.Xna.Framework.Graphics;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering
{
	// Index buffer shared by all types of quad batches
	static class QuadIndices
	{
		public const int MaxQuadsPerDrawCall = 65536 / 4; // limit of 16-bit indices
		public static readonly short[] Values = CreateIndices();

		static short[] CreateIndices()
		{
			short[] indices = new short[MaxQuadsPerDrawCall * 6];
			ReadOnlySpan<int> quadIndices = [0, 1, 2, 2, 1, 3];

			for (int i = 0; i < indices.Length; i++)
			{
				indices[i] = unchecked((short)(i / 6 * 4 + quadIndices[i % 6])); // (interpreted as unsigned)
			}

			return indices;
		}
	}

	// Accumulates quads (4 vertices each), and submits them to the GPU
	public class QuadBatch<T> where T : struct, IVertexType
	{
		readonly GraphicsDevice device;
		T[] vertices = new T[1024];
		int numVertices;

		public QuadBatch(GraphicsDevice device)
		{
			this.device = device;
		}

		// Vertex order: top left, top right, bottom left, bottom right
		public Span<T> AddQuad()
		{
			if (numVertices + 4 > vertices.Length) Array.Resize(ref vertices, vertices.Length * 2);
			Span<T> quad = vertices.AsSpan(numVertices, 4);
			numVertices += 4;
			return quad;
		}

		public void Flush(Effect effect) => Flush(effect, BlendState.NonPremultiplied, SamplerState.PointClamp);

		public void Flush(Effect effect, BlendState blendState, SamplerState samplerState)
		{
			if (numVertices == 0) return;

			device.BlendState = blendState;
			device.DepthStencilState = DepthStencilState.None;
			device.RasterizerState = RasterizerState.CullNone;
			device.SamplerStates[0] = samplerState;
			effect.CurrentTechnique.Passes[0].Apply();

			int numQuads = numVertices / 4;
			for (int start = 0; start < numQuads; start += QuadIndices.MaxQuadsPerDrawCall)
			{
				int count = Math.Min(QuadIndices.MaxQuadsPerDrawCall, numQuads - start);
				device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vertices, start * 4, count * 4, QuadIndices.Values, 0, count * 2);
			}

			numVertices = 0;
		}
	}
}
