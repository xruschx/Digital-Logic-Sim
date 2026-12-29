using System;

namespace DigitalLogicSimEvoMod.Engine
{
	public static class Mathf
	{
		public const float PI = MathF.PI;
		public const float Deg2Rad = MathF.PI / 180f;
		public const float Rad2Deg = 180f / MathF.PI;
		public const float Infinity = float.PositiveInfinity;

		public static float Abs(float v) => MathF.Abs(v);
		public static int Abs(int v) => Math.Abs(v);
		public static float Min(float a, float b) => a < b ? a : b;
		public static int Min(int a, int b) => a < b ? a : b;
		public static float Max(float a, float b) => a > b ? a : b;
		public static int Max(int a, int b) => a > b ? a : b;

		public static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
		public static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
		public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

		// Interpolation factor is clamped to the range [0, 1]
		public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
		public static float InverseLerp(float a, float b, float v) => a != b ? Clamp01((v - a) / (b - a)) : 0;

		// Note: returns 1 for an input of zero
		public static float Sign(float v) => v >= 0 ? 1 : -1;

		public static float Sqrt(float v) => MathF.Sqrt(v);
		public static float Pow(float v, float p) => MathF.Pow(v, p);
		public static float Log(float v) => MathF.Log(v);
		public static float Sin(float v) => MathF.Sin(v);
		public static float Cos(float v) => MathF.Cos(v);
		public static float Asin(float v) => MathF.Asin(v);
		public static float Acos(float v) => MathF.Acos(v);
		public static float Atan2(float y, float x) => MathF.Atan2(y, x);

		public static int RoundToInt(float v) => (int)Math.Round(v);
		public static int CeilToInt(float v) => (int)Math.Ceiling(v);
		public static int FloorToInt(float v) => (int)Math.Floor(v);
	}
}
