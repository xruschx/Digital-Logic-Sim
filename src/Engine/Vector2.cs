using System;

namespace DigitalLogicSimEvoMod.Engine
{
	[Serializable]
	public struct Vector2 : IEquatable<Vector2>
	{
		public float x;
		public float y;

		public Vector2(float x, float y)
		{
			this.x = x;
			this.y = y;
		}

		public static Vector2 zero => new(0, 0);
		public static Vector2 one => new(1, 1);
		public static Vector2 up => new(0, 1);
		public static Vector2 down => new(0, -1);
		public static Vector2 left => new(-1, 0);
		public static Vector2 right => new(1, 0);

		public readonly float sqrMagnitude => x * x + y * y;
		public readonly float magnitude => MathF.Sqrt(x * x + y * y);

		public readonly Vector2 normalized
		{
			get
			{
				float length = magnitude;
				return length > 1e-5f ? this / length : zero;
			}
		}

		public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
		public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
		public static Vector2 Min(Vector2 a, Vector2 b) => new(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
		public static Vector2 Max(Vector2 a, Vector2 b) => new(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
		public static Vector2 Scale(Vector2 a, Vector2 b) => new(a.x * b.x, a.y * b.y);

		public static Vector2 Lerp(Vector2 a, Vector2 b, float t)
		{
			t = Mathf.Clamp01(t);
			return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
		}

		public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
		public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
		public static Vector2 operator -(Vector2 a) => new(-a.x, -a.y);
		public static Vector2 operator *(Vector2 a, Vector2 b) => new(a.x * b.x, a.y * b.y);
		public static Vector2 operator *(Vector2 a, float s) => new(a.x * s, a.y * s);
		public static Vector2 operator *(float s, Vector2 a) => new(a.x * s, a.y * s);
		public static Vector2 operator /(Vector2 a, Vector2 b) => new(a.x / b.x, a.y / b.y);
		public static Vector2 operator /(Vector2 a, float s) => new(a.x / s, a.y / s);

		// Note: the equality operators are approximate (wire editing etc. relies on this). Use Equals for an exact comparison.
		public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f;
		public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);

		public static implicit operator Vector2(Vector3 v) => new(v.x, v.y);
		public static implicit operator Vector3(Vector2 v) => new(v.x, v.y);

		public readonly bool Equals(Vector2 other) => x == other.x && y == other.y;
		public readonly override bool Equals(object obj) => obj is Vector2 other && Equals(other);
		public readonly override int GetHashCode() => HashCode.Combine(x, y);
		public readonly override string ToString() => FormattableString.Invariant($"({x:0.00}, {y:0.00})");
	}

	[Serializable]
	public struct Vector2Int : IEquatable<Vector2Int>
	{
		public int x;
		public int y;

		public Vector2Int(int x, int y)
		{
			this.x = x;
			this.y = y;
		}

		public static Vector2Int zero => new(0, 0);
		public static Vector2Int up => new(0, 1);
		public static Vector2Int down => new(0, -1);
		public static Vector2Int left => new(-1, 0);
		public static Vector2Int right => new(1, 0);

		public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new(a.x + b.x, a.y + b.y);
		public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new(a.x - b.x, a.y - b.y);
		public static Vector2Int operator -(Vector2Int a) => new(-a.x, -a.y);
		public static Vector2Int operator *(Vector2Int a, int s) => new(a.x * s, a.y * s);
		public static bool operator ==(Vector2Int a, Vector2Int b) => a.x == b.x && a.y == b.y;
		public static bool operator !=(Vector2Int a, Vector2Int b) => !(a == b);

		public static implicit operator Vector2(Vector2Int v) => new(v.x, v.y);

		public readonly bool Equals(Vector2Int other) => this == other;
		public readonly override bool Equals(object obj) => obj is Vector2Int other && this == other;
		public readonly override int GetHashCode() => HashCode.Combine(x, y);
		public readonly override string ToString() => $"({x}, {y})";
	}
}
