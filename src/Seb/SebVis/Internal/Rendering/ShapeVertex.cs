using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering
{
	// See Shape.vert for a description of the fields
	[StructLayout(LayoutKind.Sequential)]
	public struct ShapeVertex : IVertexType
	{
		public Vector4 position;
		public Vector4 col;
		public Vector4 uvSize;
		public Vector4 pos;
		public Vector4 endPoints;
		public Vector4 mask;

		public static readonly string[] AttributeNames = ["a_position", "a_col", "a_uvSize", "a_pos", "a_endPoints", "a_mask"];

		public static readonly VertexDeclaration Declaration = new(
			new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.Position, 0),
			new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.Color, 0),
			new VertexElement(32, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 0),
			new VertexElement(48, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
			new VertexElement(64, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2),
			new VertexElement(80, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 3)
		);

		readonly VertexDeclaration IVertexType.VertexDeclaration => Declaration;
	}
}
