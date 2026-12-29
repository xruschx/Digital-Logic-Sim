using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering
{
	// See Image.vert for a description of the fields
	[StructLayout(LayoutKind.Sequential)]
	public struct ImageVertex : IVertexType
	{
		public Vector4 position;

		public static readonly string[] AttributeNames = ["a_position"];

		public static readonly VertexDeclaration Declaration = new(new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.Position, 0));

		readonly VertexDeclaration IVertexType.VertexDeclaration => Declaration;
	}
}
