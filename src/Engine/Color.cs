using System;

namespace DigitalLogicSimEvoMod.Engine
{
	// Floating point RGBA colour (as opposed to MonoGame's Color, which only has 8 bits per channel)
	[Serializable]
	public struct Color : IEquatable<Color>
	{
		public float r;
		public float g;
		public float b;
		public float a;

		public Color(float r, float g, float b, float a = 1)
		{
			this.r = r;
			this.g = g;
			this.b = b;
			this.a = a;
		}

		public static Color white => new(1, 1, 1);
		public static Color black => new(0, 0, 0);
		public static Color clear => new(0, 0, 0, 0);
		public static Color red => new(1, 0, 0);
		public static Color blue => new(0, 0, 1);
		public static Color gray => new(0.5f, 0.5f, 0.5f);
		public static Color magenta => new(1, 0, 1);
		public static Color yellow => new(1, 0.92156863f, 0.015686275f);

		public static Color Lerp(Color a, Color b, float t)
		{
			t = Mathf.Clamp01(t);
			return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
		}

		public static void RGBToHSV(Color col, out float h, out float s, out float v)
		{
			float max = Mathf.Max(col.r, Mathf.Max(col.g, col.b));
			float min = Mathf.Min(col.r, Mathf.Min(col.g, col.b));
			float delta = max - min;

			v = max;
			s = max > 0 ? delta / max : 0;
			h = 0;
			if (delta <= 0) return;

			if (col.r == max) h = (col.g - col.b) / delta;
			else if (col.g == max) h = 2 + (col.b - col.r) / delta;
			else h = 4 + (col.r - col.g) / delta;

			h /= 6;
			if (h < 0) h += 1;
		}

		public static Color HSVToRGB(float h, float s, float v)
		{
			if (s == 0) return new Color(v, v, v);
			if (v == 0) return black;

			float sector = h * 6;
			int i = (int)MathF.Floor(sector);
			float f = sector - i;
			float p = v * (1 - s);
			float q = v * (1 - s * f);
			float t = v * (1 - s * (1 - f));

			return (((i % 6) + 6) % 6) switch
			{
				0 => new Color(v, t, p),
				1 => new Color(q, v, p),
				2 => new Color(p, v, t),
				3 => new Color(p, q, v),
				4 => new Color(t, p, v),
				_ => new Color(v, p, q)
			};
		}

		public static Color operator +(Color x, Color y) => new(x.r + y.r, x.g + y.g, x.b + y.b, x.a + y.a);
		public static Color operator -(Color x, Color y) => new(x.r - y.r, x.g - y.g, x.b - y.b, x.a - y.a);
		public static Color operator *(Color x, Color y) => new(x.r * y.r, x.g * y.g, x.b * y.b, x.a * y.a);
		public static Color operator *(Color x, float s) => new(x.r * s, x.g * s, x.b * s, x.a * s);
		public static Color operator *(float s, Color x) => x * s;
		public static Color operator /(Color x, float s) => new(x.r / s, x.g / s, x.b / s, x.a / s);

		// Note: approximate comparison. Use Equals for an exact one.
		public static bool operator ==(Color x, Color y)
		{
			Color d = x - y;
			return d.r * d.r + d.g * d.g + d.b * d.b + d.a * d.a < 1e-10f;
		}

		public static bool operator !=(Color x, Color y) => !(x == y);

		public readonly bool Equals(Color other) => r == other.r && g == other.g && b == other.b && a == other.a;
		public readonly override bool Equals(object obj) => obj is Color other && Equals(other);
		public readonly override int GetHashCode() => HashCode.Combine(r, g, b, a);
		public readonly override string ToString() => FormattableString.Invariant($"RGBA({r:0.000}, {g:0.000}, {b:0.000}, {a:0.000})");
	}
}
