using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Graphics.World
{
	// Drawing of the resistor circuit symbol (used instead of the regular chip body)
	public static class ResistorSymbol
	{
		const float zigzagHalfWidth = GridSize * 2.5f;
		const float zigzagHalfHeight = 0.12f;
		const int numPeaks = 7; // alternating between up and down (starts and ends with up)
		const float lineThickness = 0.016f; // distance from centre of line to its edge

		const float valueOffsetY = 0.25f;
		const float valueOffsetX = 0.18f;
		const float valueHeight = 0.2f;

		// Distance from centre of a horizontal resistor to the top of the text displaying its value
		public const float ValueTop = valueOffsetY + valueHeight / 2;

		public static readonly Color DefaultColour = new(0.95f, 0.97f, 0.98f);

		static readonly Vector2[] zigzag = CreateZigzag();
		static readonly Vector2[] pointsWorld = new Vector2[zigzag.Length];

		// Zigzag and leads (drawn beneath the pins)
		public static void DrawBody(SubChipInstance resistor)
		{
			for (int i = 0; i < zigzag.Length; i++)
			{
				pointsWorld[i] = resistor.Position + resistor.ApplyRotation(zigzag[i]);
			}

			Vector2 start = resistor.InputPins[0].GetWorldPos();
			Vector2 end = resistor.OutputPins[0].GetWorldPos();

			if (HoverGlow.IsHighlighted(resistor))
			{
				// (ends before the pins, so that it doesn't cover the wires connected to them)
				Vector2 inset = (end - start).normalized * HoverGlow.Size;
				for (int i = 0; i < HoverGlow.NumSteps; i++)
				{
					DrawLines(start + inset, end - inset, lineThickness + HoverGlow.StepSize(i), HoverGlow.OpaqueStepColour(i));
				}
			}

			DrawLines(start, end, lineThickness, HoverGlow.BodyColour(resistor, resistor.Colour));
		}

		static void DrawLines(Vector2 start, Vector2 end, float thickness, Color col)
		{
			Draw.Line(start, pointsWorld[0], thickness, col);
			Draw.LinePath(pointsWorld, thickness, col);
			Draw.Line(pointsWorld[^1], end, thickness, col);
		}

		public static void DrawValue(SubChipInstance resistor)
		{
			// Value is displayed above the resistor, or to the right of it if vertical
			Vector2 offset = resistor.IsSideways ? Vector2.right * valueOffsetX : Vector2.up * valueOffsetY;
			Anchor anchor = resistor.IsSideways ? Anchor.TextCentreLeft : Anchor.TextCentre;
			Draw.Text(FontBold, resistor.resistanceString, valueHeight, resistor.Position + offset, anchor, Color.white);
		}

		static Vector2[] CreateZigzag()
		{
			Vector2[] points = new Vector2[numPeaks + 2];
			const float peakSpacing = zigzagHalfWidth * 2 / numPeaks;
			points[0] = new Vector2(-zigzagHalfWidth, 0);
			points[^1] = new Vector2(zigzagHalfWidth, 0);

			for (int i = 0; i < numPeaks; i++)
			{
				float y = i % 2 == 0 ? zigzagHalfHeight : -zigzagHalfHeight;
				points[i + 1] = new Vector2(-zigzagHalfWidth + peakSpacing * (i + 0.5f), y);
			}

			return points;
		}
	}
}
