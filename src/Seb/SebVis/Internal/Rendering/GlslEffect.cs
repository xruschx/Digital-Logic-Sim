using System;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework.Graphics;

namespace DigitalLogicSimEvoMod.Seb.SebVis.Internal.Rendering
{
	// Creates a MonoGame effect directly from GLSL source code.
	//
	// The usual approach would be to write the shader in HLSL and have MonoGame's effect compiler translate it to GLSL at build time.
	// However, that compiler depends on Wine when running on Mac or Linux. Its output for OpenGL is nothing more than GLSL source code
	// wrapped in a simple container format though (called MGFX), so we can skip it altogether by writing that container ourselves.
	// For reference, the format is defined by the reader code in MonoGame's Effect.cs and Shader.cs
	public static class GlslEffect
	{
		const int Signature = 0x5846474D; // "MGFX"
		const byte FormatVersion = 11;
		const byte OpenGLProfile = 0;

		// Attribute names must be given in the same order as the elements in the vertex declaration.
		// Texture name is optional. If specified, the texture must be assigned to the effect parameter with this name.
		public static Effect Create(GraphicsDevice device, string shaderName, VertexDeclaration vertexDeclaration, string[] attributeNames, string textureName = null)
		{
			string vertexSource = LoadSource(shaderName + ".vert");
			string fragmentSource = LoadSource(shaderName + ".frag");

			using MemoryStream stream = new();
			using BinaryWriter writer = new(stream);

			// ---- Header ----
			writer.Write(Signature);
			writer.Write(FormatVersion);
			writer.Write(OpenGLProfile);
			writer.Write(CalculateKey(vertexSource + fragmentSource)); // effects are cached by this key

			// ---- Constant buffers ----
			writer.Write(0);

			// ---- Shaders ----
			writer.Write(2);

			WriteShaderSource(writer, true, shaderName + ".vert", vertexSource);
			writer.Write((byte)0); // num samplers
			writer.Write((byte)0); // num constant buffers
			VertexElement[] elements = vertexDeclaration.GetVertexElements();
			if (elements.Length != attributeNames.Length) throw new ArgumentException("Attribute names don't match vertex declaration");
			writer.Write((byte)elements.Length);
			for (int i = 0; i < elements.Length; i++)
			{
				writer.Write(attributeNames[i]);
				writer.Write((byte)elements[i].VertexElementUsage);
				writer.Write((byte)elements[i].UsageIndex);
				writer.Write((short)0); // location (looked up at runtime)
			}

			WriteShaderSource(writer, false, shaderName + ".frag", fragmentSource);
			writer.Write((byte)(textureName == null ? 0 : 1)); // num samplers
			if (textureName != null)
			{
				writer.Write((byte)0); // sampler type (2D)
				writer.Write((byte)0); // texture slot
				writer.Write((byte)0); // sampler slot
				writer.Write(false); // has sampler state
				writer.Write(textureName);
				writer.Write((byte)0); // index of corresponding effect parameter
			}

			writer.Write((byte)0); // num constant buffers
			writer.Write((byte)0); // num attributes

			// ---- Parameters ----
			writer.Write(textureName == null ? 0 : 1);
			if (textureName != null)
			{
				writer.Write((byte)EffectParameterClass.Object);
				writer.Write((byte)EffectParameterType.Texture2D);
				writer.Write(textureName);
				writer.Write(string.Empty); // semantic
				writer.Write(0); // num annotations
				writer.Write((byte)0); // num rows
				writer.Write((byte)0); // num columns
				writer.Write(0); // num elements
				writer.Write(0); // num struct members
			}

			// ---- Techniques ----
			writer.Write(1);
			writer.Write(shaderName);
			writer.Write(0); // num annotations
			writer.Write(1); // num passes
			writer.Write("Pass0");
			writer.Write(0); // num annotations
			writer.Write(0); // vertex shader index
			writer.Write(1); // pixel shader index
			writer.Write(false); // has blend state
			writer.Write(false); // has depth state
			writer.Write(false); // has rasterizer state

			// ---- Tail ----
			writer.Write(Signature);
			writer.Flush();

			return new Effect(device, stream.ToArray());
		}

		static void WriteShaderSource(BinaryWriter writer, bool isVertexShader, string fileName, string source)
		{
			writer.Write(isVertexShader);
			writer.Write(fileName);
			writer.Write("main");
			byte[] bytes = Encoding.ASCII.GetBytes(source);
			writer.Write(bytes.Length);
			writer.Write(bytes);
		}

		static string LoadSource(string fileName)
		{
			using Stream stream = typeof(GlslEffect).Assembly.GetManifestResourceStream("Shaders/" + fileName);
			if (stream == null) throw new FileNotFoundException("Shader not found: " + fileName);
			using StreamReader reader = new(stream);
			return reader.ReadToEnd();
		}

		static int CalculateKey(string text)
		{
			// FNV-1a
			uint hash = 2166136261;
			foreach (char c in text) hash = (hash ^ c) * 16777619;
			return unchecked((int)hash);
		}
	}
}
