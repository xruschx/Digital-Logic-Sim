using System;
using DigitalLogicSimEvoMod.Engine;
using static System.Math;

namespace DigitalLogicSimEvoMod.Seb.Helpers
{
	public static class Maths
	{
		public static Vector2 RotateClockwise(Vector2 v, int quarterTurns) => (quarterTurns % 4) switch
		{
			1 => new Vector2(v.y, -v.x),
			2 => -v,
			3 => new Vector2(-v.y, v.x),
			_ => v
		};

		#region #Constants

		const float Epsilon = 1.175494351E-38f;

		#endregion

		#region #Easing

		public static float EaseQuadInOut(float t) => 3 * Square(Clamp01(t)) - 2 * Cube(Clamp01(t));

		#endregion

		#region #ShapesAndLines2D

		/// <summary>
		///     Returns the signed area of a triangle in 2D space.
		///     The sign depends on whether the points are given in clockwise (negative) or counter-clockwise (positive) order.
		/// </summary>
		static float TriangleAreaSigned2D(Vector2 a, Vector2 b, Vector2 c) => 0.5f * ((a.x - b.x) * (a.y - c.y) + (a.y - b.y) * (c.x - a.x));

		/*  // ---- Unoptimized version ----
		 *  // Consider AC as the base, and calculate line perpendicular to it (of same length).
		 *	// Then, take adjacent edge such as AB and project it onto that to get height * base
		 *	Vector2 baseEdge = c - a;
		 *	Vector2 basePerp = new Vector2(-baseEdge.y, baseEdge.x);
		 *	return 0.5f * Vector2.Dot(basePerp, a - b);
		 */

		public static bool PointInCircle2D(Vector2 point, Vector2 circleCentre, float circleRadius) => (point - circleCentre).sqrMagnitude <= circleRadius * circleRadius;

		/// <summary> Test if point p is inside the triangle (a, b, c) </summary>
		public static bool TriangleContainsPoint(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
		{
			// Thanks to https://stackoverflow.com/a/14382692
			float area = TriangleAreaSigned2D(a, b, c);
			float s = (a.y * c.x - a.x * c.y + (c.y - a.y) * p.x + (a.x - c.x) * p.y) * Mathf.Sign(area);
			float t = (a.x * b.y - a.y * b.x + (a.y - b.y) * p.x + (b.x - a.x) * p.y) * Mathf.Sign(area);
			return s >= 0 && t >= 0 && s + t < 2 * Mathf.Abs(area);
		}

		public static bool PointInBox2D(Vector2 point, Vector2 boxCentre, Vector2 boxSize)
		{
			float ox = Mathf.Abs(point.x - boxCentre.x);
			float oy = Mathf.Abs(point.y - boxCentre.y);
			return ox < boxSize.x / 2 && oy < boxSize.y / 2;
		}

		public static bool BoxesOverlap(Vector2 centreA, Vector2 sizeA, Vector2 centreB, Vector2 sizeB)
		{
			float leftA = centreA.x - sizeA.x / 2;
			float rightA = centreA.x + sizeA.x / 2;
			float topA = centreA.y + sizeA.y / 2;
			float bottomA = centreA.y - sizeA.y / 2;

			float leftB = centreB.x - sizeB.x / 2;
			float rightB = centreB.x + sizeB.x / 2;
			float topB = centreB.y + sizeB.y / 2;
			float bottomB = centreB.y - sizeB.y / 2;

			return leftA <= rightB && rightA >= leftB && topA >= bottomB && bottomA <= topB;
		}

		#endregion

		#region #LineAndRayIntersections

		/// <summary> Get point on the line segment (a1, a2) that's closest to the given point (p) </summary>
		public static Vector3 ClosestPointOnLineSegment(Vector3 p, Vector3 a1, Vector3 a2)
		{
			Vector3 lineDelta = a2 - a1;
			Vector3 pointDelta = p - a1;
			float sqrLineLength = lineDelta.sqrMagnitude;

			if (sqrLineLength == 0)
				return a1;

			float t = Mathf.Clamp01(Vector3.Dot(pointDelta, lineDelta) / sqrLineLength);
			return a1 + lineDelta * t;
		}

		/// <summary> Calculates smallest distance from given point to the line segment (a1, a2)</summary>
		public static float SqrDistanceToLineSegment(Vector3 p, Vector3 a1, Vector3 a2) => (p - ClosestPointOnLineSegment(p, a1, a2)).sqrMagnitude;

		/// <summary> Test if two infinite 2D lines intersect (true unless parallel), and get point of intersection </summary>
		public static (bool intersects, Vector2 point) LineIntersectsLine(Vector2 a1, Vector2 a2, Vector2 b1, Vector2 b2)
		{
			float d = (a1.x - a2.x) * (b1.y - b2.y) - (a1.y - a2.y) * (b1.x - b2.x);
			// Check if parallel
			if (ApproximatelyEqual(d, 0))
			{
				return (false, Vector2.zero);
			}

			float n = (a1.x - b1.x) * (b1.y - b2.y) - (a1.y - b1.y) * (b1.x - b2.x);
			float t = n / d;
			Vector2 intersectionPoint = a1 + (a2 - a1) * t;
			return (true, intersectionPoint);
		}

		#endregion

		#region #VectorUtils

		public static Vector2 Abs(Vector2 vec) => new(MathF.Abs(vec.x), MathF.Abs(vec.y));

		#endregion

		#region #Miscellaneous

		public static float Lerp(float a, float b, float t)
		{
			return a * (1 - t) + b * t;
		}

		public static float AbsoluteMax(float a, float b) => Mathf.Abs(a) > Mathf.Abs(b) ? a : b;

		static bool ApproximatelyEqual(float a, float b) => Math.Abs(a - b) < Epsilon;

		static float Clamp01(float t) => Clamp(t, 0, 1);
		static float Square(float x) => x * x;
		static float Cube(float x) => x * x * x;

		public static int TwosComplement(uint unsignedValue, int numBits)
		{
			if (numBits < 32)
			{
				uint unsignedRange = 1u << numBits;
				uint firstNegativeValue = unsignedRange >> 1;

				if (unsignedValue >= firstNegativeValue)
				{
					return (int)(unsignedValue - unsignedRange);
				}
			}

			return (int)unsignedValue;
		}

		#endregion
	}
}