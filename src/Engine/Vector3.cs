using System;

namespace DigitalLogicSimEvoMod.Engine
{
	[Serializable]
	public struct Vector3 : IEquatable<Vector3>
	{
		public float x;
		public float y;
		public float z;

		public Vector3(float x, float y, float z = 0)
		{
			this.x = x;
			this.y = y;
			this.z = z;
		}

		public static Vector3 zero => new(0, 0);

		public readonly float sqrMagnitude => x * x + y * y + z * z;
		public readonly float magnitude => MathF.Sqrt(sqrMagnitude);

		public readonly Vector3 normalized
		{
			get
			{
				float length = magnitude;
				return length > 1e-5f ? this / length : zero;
			}
		}

		public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
		public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);

		public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
		public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
		public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
		public static Vector3 operator *(Vector3 a, float s) => new(a.x * s, a.y * s, a.z * s);
		public static Vector3 operator *(float s, Vector3 a) => new(a.x * s, a.y * s, a.z * s);
		public static Vector3 operator /(Vector3 a, float s) => new(a.x / s, a.y / s, a.z / s);
		public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
		public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);

		public readonly bool Equals(Vector3 other) => x == other.x && y == other.y && z == other.z;
		public readonly override bool Equals(object obj) => obj is Vector3 other && Equals(other);
		public readonly override int GetHashCode() => HashCode.Combine(x, y, z);
		public readonly override string ToString() => FormattableString.Invariant($"({x:0.00}, {y:0.00}, {z:0.00})");
	}
}
