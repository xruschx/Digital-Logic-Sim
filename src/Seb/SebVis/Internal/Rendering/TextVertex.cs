using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering
{
	// See Text.vert for a description of the fields
	[StructLayout(LayoutKind.Sequential)]
	public struct TextVertex : IVertexType
	{
		public Vector4 position;
		public Vector4 col;
		public Vector4 glyphPos;
		public Vector4 mask;
		public Vector4 curves;

		public static readonly string[] AttributeNames = ["a_position", "a_col", "a_glyphPos", "a_mask", "a_curves"];

		public static readonly VertexDeclaration Declaration = new(
			new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.Position, 0),
			new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.Color, 0),
			new VertexElement(32, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 0),
			new VertexElement(48, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
			new VertexElement(64, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2)
		);

		readonly VertexDeclaration IVertexType.VertexDeclaration => Declaration;
	}
}
