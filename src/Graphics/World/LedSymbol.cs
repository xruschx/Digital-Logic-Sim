using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers;
using DigitalLogicSimEvoMod.Seb.SebVis;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Graphics.World
{
	// Drawing of the LED circuit symbol (used instead of the regular chip body). Lights up depending on the current.
	// Positions are relative to the centre of the circle, with the anode on the left (unless rotated).
	public static class LedSymbol
	{
		const float radius = GridSize * 2.5f;
		const float outlineThickness = 0.02f;
		const float lineThickness = 0.014f; // distance from centre of line to its edge

		// Triangle and bar of the diode
		const float diodeHalfWidth = 0.11f;
		const float diodeHalfHeight = 0.135f;
		const float innerEndX = radius - outlineThickness - lineThickness; // where the lines end within the circle

		// Arrows representing the emitted light
		const float arrowLength = 0.14f;
		const float arrowHeadLength = 0.06f;
		const float arrowHeadHalfWidth = 0.035f;
		const float arrowSpacing = 0.12f;

		// Letters next to the leads
		const float fontSizePinLetter = 0.16f;
		const float letterDst = 0.46f;
		const float letterOffset = 0.11f;

		const int numGlowSteps = 6;
		const float glowSize = 0.4f; // distance by which the glow extends past the circle (at full brightness)

		public const float DamageIconSize = 0.5f;
		public static readonly Vector2 DamageIconOffset = new(0.26f, -0.26f);

		static readonly Color lineCol = new(0.13f, 0.14f, 0.15f);
		static readonly Color arrowColOff = new(0.6f, 0.62f, 0.64f);

		// Wires leading from the pins to the circle (drawn beneath the pins)
		public static void DrawLeads(SubChipInstance led)
		{
			Draw.Line(led.InputPins[0].GetWorldPos(), ToWorld(led, new Vector2(-radius, 0)), lineThickness, lineCol);
			Draw.Line(led.OutputPins[0].GetWorldPos(), ToWorld(led, new Vector2(radius, 0)), lineThickness, lineCol);
		}

		public static void DrawGlow(SubChipInstance led) => HoverGlow.DrawAroundCircle(led.Position, radius);

		public static void DrawBody(LedInstance led)
		{
			float brightness = led.IsDamaged ? 0 : led.Brightness;
			Color litCol = led.Colour;
			Color bodyCol = Color.Lerp(ColHelper.Darken(litCol, 0.62f), litCol, brightness);

			// Glow
			for (int i = 0; i < numGlowSteps && brightness > 0.02f; i++)
			{
				float t = (i + 1f) / numGlowSteps;
				Draw.Point(led.Position, radius + glowSize * brightness * t, ColHelper.WithAlpha(litCol, 0.1f * brightness));
			}

			Draw.Point(led.Position, radius, lineCol);
			Draw.Point(led.Position, radius - outlineThickness, HoverGlow.BodyColour(led, bodyCol));

			// Bright spot in the middle
			Color centreCol = Color.Lerp(litCol, Color.white, 0.75f);
			for (int i = 0; i < numGlowSteps && brightness > 0.02f; i++)
			{
				float t = 1 - i / (float)numGlowSteps;
				Draw.Point(led.Position, (radius - outlineThickness) * 0.85f * t, ColHelper.WithAlpha(centreCol, 0.16f * brightness));
			}

			// Diode
			Color symbolCol = brightness > 0.3f || ColHelper.ShouldUseBlackText(bodyCol) ? lineCol : Color.white;
			DrawLine(led, new Vector2(-innerEndX, 0), new Vector2(innerEndX, 0), symbolCol);
			DrawLine(led, new Vector2(diodeHalfWidth, -diodeHalfHeight), new Vector2(diodeHalfWidth, diodeHalfHeight), symbolCol);
			Draw.Triangle(ToWorld(led, new Vector2(diodeHalfWidth, 0)), ToWorld(led, new Vector2(-diodeHalfWidth, -diodeHalfHeight)), ToWorld(led, new Vector2(-diodeHalfWidth, diodeHalfHeight)), symbolCol);

			// Light (not drawn for damaged leds, since the arrows would stick out from behind the damage icon)
			Color arrowCol = Color.Lerp(arrowColOff, litCol, brightness > 0.02f ? 1 : 0);
			Vector2 dir = new Vector2(1, 1).normalized;
			Vector2 perp = new(dir.y, -dir.x);
			for (int i = 0; i < 2 && !led.IsDamaged; i++)
			{
				Vector2 start = dir * (radius + 0.04f) + perp * (arrowSpacing * (i - 0.5f));
				Vector2 tip = start + dir * arrowLength;
				Vector2 headBase = tip - dir * arrowHeadLength;
				DrawLine(led, start, headBase, arrowCol);
				Draw.Triangle(ToWorld(led, tip), ToWorld(led, headBase + perp * arrowHeadHalfWidth), ToWorld(led, headBase - perp * arrowHeadHalfWidth), arrowCol);
			}

			if (!led.ShowPinLabels) return;

			// Letters for anode and cathode always stay upright (above the leads, or to the left of them if vertical, to keep clear of the damage icon)
			Vector2 offset = led.IsSideways ? Vector2.left * letterOffset : Vector2.up * letterOffset;
			Draw.Text(FontBold, "A", fontSizePinLetter, ToWorld(led, new Vector2(-letterDst, 0)) + offset, Anchor.TextCentre, Color.white);
			Draw.Text(FontBold, "K", fontSizePinLetter, ToWorld(led, new Vector2(letterDst, 0)) + offset, Anchor.TextCentre, Color.white);
		}

		static void DrawLine(SubChipInstance led, Vector2 a, Vector2 b, Color col) => Draw.Line(ToWorld(led, a), ToWorld(led, b), lineThickness, col);

		static Vector2 ToWorld(SubChipInstance led, Vector2 pos) => led.Position + led.ApplyRotation(pos);
	}
}
