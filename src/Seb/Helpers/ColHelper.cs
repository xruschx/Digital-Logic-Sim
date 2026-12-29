using System;
using System.Globalization;
using DigitalLogicSimEvoMod.Engine;
using Random = System.Random;

namespace DigitalLogicSimEvoMod.Seb.Helpers
{
	public class ColHelper
	{
		public static Color WithAlpha(Color col, float a) => new(col.r, col.g, col.b, a);

		public static Color MakeCol(float value) => new(value, value, value);
		public static Color MakeCol(double value) => new((float)value, (float)value, (float)value);
		public static Color MakeCol(double r, double g, double b) => new((float)r, (float)g, (float)b);
		public static Color MakeCol255(int v) => MakeCol255(v, v, v, 255);
		public static Color MakeCol255(int r, int g, int b) => MakeCol255(r, g, b, 255);
		public static Color MakeCol255(int r, int g, int b, int a) => new(r / 255f, g / 255f, b / 255f, a / 255f);

		public static Color MakeCol(string hex)
		{
			return TryParseHexCode(hex, out Color col) ? col : Color.magenta;
		}

		// Get hex code in format "RRGGBBAA"
		public static string ToHexCode(Color col)
		{
			return $"{ToByte(col.r):X2}{ToByte(col.g):X2}{ToByte(col.b):X2}{ToByte(col.a):X2}";
			static byte ToByte(float v) => (byte)Math.Round(Mathf.Clamp01(v) * 255);
		}

		// Parse hex code. Can be in format "RRGGBBAA" or "RRGGBB". Doesn't matter if code starts with # or not.
		public static bool TryParseHexCode(ReadOnlySpan<char> code, out Color col)
		{
			col = Color.magenta;
			if (code.Length > 0 && code[0] == '#') code = code.Slice(1);

			// invalid length
			if (code.Length is not (6 or 8)) return false;
			bool hasAlpha = code.Length == 8;

			// ensure all inputs are valid hex values
			foreach (char c in code)
			{
				if (!char.IsAsciiHexDigit(c)) return false;
			}

			byte r = byte.Parse(code.Slice(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
			byte g = byte.Parse(code.Slice(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
			byte b = byte.Parse(code.Slice(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
			byte a = hasAlpha ? byte.Parse(code.Slice(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) : (byte)255;

			const float byteToFloat = 1 / 255f;
			col = new Color(r * byteToFloat, g * byteToFloat, b * byteToFloat, a * byteToFloat);
			return true;
		}


		public static bool ShouldUseBlackText(Color backgroundCol) => Luminance(backgroundCol) > 0.57f;

		public static Color GenerateRandomColour(Random rng)
		{
			float hue = (float)rng.NextDouble();
			float sat = Mathf.Lerp(0.2f, 1, (float)rng.NextDouble());
			float val = Mathf.Lerp(0.2f, 1, (float)rng.NextDouble());
			return Color.HSVToRGB(hue, sat, val);
		}

		public static float Luminance(Color col) => 0.2126f * col.r + 0.7152f * col.g + 0.0722f * col.b;

		public static float Saturation(Color col)
		{
			Color.RGBToHSV(col, out _, out float s, out _);
			return s;
		}

		public static Color Darken(Color col, float darkenAmount, float desaturateAmount = 0) => TweakHSV(col, 0, -desaturateAmount, -darkenAmount);

		public static Color Brighten(Color col, float brightenAmount, float saturateAmount = 0) => TweakHSV(col, 0, saturateAmount, brightenAmount);

		public static (float h, float s, float v) GetHSV(Color col)
		{
			Color.RGBToHSV(col, out float h, out float s, out float v);
			return (h, s, v);
		}

		public static float GetValue_HSV(Color col) => Math.Max(col.r, Math.Max(col.g, col.b));

		public static Color TweakHSV(Color col, float deltaH, float deltaS, float deltaV)
		{
			Color.RGBToHSV(col, out float h, out float s, out float v);
			h = (h + deltaH + 1) % 1;
			s = Mathf.Clamp01(s + deltaS);
			v = Mathf.Clamp01(v + deltaV);
			return Color.HSVToRGB(h, s, v);
		}
	}
}