using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers;
using DigitalLogicSimEvoMod.Seb.SebVis;

namespace DigitalLogicSimEvoMod.Graphics.World
{
	public static class WireDrawer
	{
		public static float DrawWireStraight(Vector2[] points, float thickness, Color col, Vector2 interactPos)
		{
			float interactSqrDst = float.MaxValue;
			Vector2 inA = points[0];

			for (int i = 1; i < points.Length; i++)
			{
				Vector2 inB = points[i];
				WireSegmentDraw(inA, inB, thickness, col, interactPos, ref interactSqrDst);
				inA = inB;
			}

			return interactSqrDst;
		}

		static void WireSegmentDraw(Vector2 start, Vector2 end, float thickness, Color col, Vector2 interactPos, ref float minSqrDst)
		{
			Draw.Line(start, end, thickness, col);
			float sqrDst = Maths.SqrDistanceToLineSegment(interactPos, start, end);
			if (sqrDst < minSqrDst) minSqrDst = sqrDst;
		}
	}
}