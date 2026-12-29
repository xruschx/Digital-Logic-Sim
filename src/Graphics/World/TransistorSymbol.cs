using System;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers;
using DigitalLogicSimEvoMod.Seb.SebVis;
using DigitalLogicSimEvoMod.Simulation.BuiltinChips;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Graphics.World
{
	// Layout and drawing of the NPN circuit symbol (used instead of the regular chip body).
	// All positions are relative to the centre of the circle.
	public static class TransistorSymbol
	{
		// Pins are a whole number of grid units apart, so that straight wires can be drawn between them
		const float pinDst = GridSize * 5;
		const float leadX = GridSize; // x position of collector and emitter
		const float radius = GridSize * 2.5f;
		const float outlineThickness = 0.02f;

		const float barX = -radius * 0.4f;
		const float barHalfHeight = radius * 0.55f;
		const float barThickness = 0.04f;
		const float lineThickness = 0.014f; // distance from centre of line to its edge
		const float barJoinY = radius * 0.25f; // where collector and emitter lines meet the bar
		const float bendY = radius * 0.78f; // where collector and emitter lines become vertical

		// Where the lines within the circle end (so that they don't overlap the outline)
		const float innerEndX = radius - outlineThickness - lineThickness;
		const float innerEndY = radius * 0.81f; // (at x position of collector and emitter)

		const float arrowLength = 0.13f;
		const float arrowHalfWidth = 0.06f;
		const float fontSizePinLetter = 0.16f;
		const float warningSize = 0.12f;

		static readonly Color lineCol = new(0.13f, 0.14f, 0.15f);
		static readonly Color lineColOnDarkBody = new(0.95f, 0.97f, 0.98f);
		public static readonly Color DefaultColour = new(0.95f, 0.97f, 0.98f);
		static readonly Color warningCol = new(1f, 0.78f, 0.15f);

		// At the right of the circle, where there are no pins
		public const float DamageIconSize = 0.5f;
		public static readonly Vector2 DamageIconOffset = new(radius, 0);

		public static readonly Vector2 Size = Vector2.one * (pinDst * 2);

		public static (Vector2 pos, Vector2 forwardDir) GetPinLayout(int pinID) => pinID switch
		{
			BC547Chip.BasePinID => (new Vector2(-pinDst, 0), Vector2.left),
			BC547Chip.CollectorPinID => (new Vector2(leadX, pinDst), Vector2.up),
			BC547Chip.EmitterPinID => (new Vector2(leadX, -pinDst), Vector2.down),
			_ => throw new ArgumentOutOfRangeException(nameof(pinID))
		};

		public static bool ContainsPoint(SubChipInstance transistor, Vector2 point) => (point - transistor.Position).sqrMagnitude < radius * radius;

		// Wires leading from the pins to the circle (drawn beneath the pins)
		public static void DrawLeads(Vector2 centre)
		{
			DrawLine(centre, new Vector2(-pinDst, 0), new Vector2(-radius, 0), lineCol);
			DrawLine(centre, new Vector2(leadX, pinDst), new Vector2(leadX, bendY), lineCol);
			DrawLine(centre, new Vector2(leadX, -pinDst), new Vector2(leadX, -bendY), lineCol);
		}

		public static void DrawGlow(Vector2 centre) => HoverGlow.DrawAroundCircle(centre, radius);

		public static void DrawBody(SubChipInstance transistor)
		{
			Vector2 centre = transistor.Position;
			Color bodyCol = transistor.Colour;
			Color symbolCol = ColHelper.ShouldUseBlackText(bodyCol) ? lineCol : lineColOnDarkBody;

			Draw.Point(centre, radius, lineCol);
			Draw.Point(centre, radius - outlineThickness, HoverGlow.BodyColour(transistor, bodyCol));

			// Base
			DrawLine(centre, new Vector2(-innerEndX, 0), new Vector2(barX, 0), symbolCol);
			Draw.Quad(centre + new Vector2(barX, 0), new Vector2(barThickness, barHalfHeight * 2), symbolCol);

			// Collector
			Vector2 collectorBend = new(leadX, bendY);
			DrawLine(centre, new Vector2(barX, barJoinY), collectorBend, symbolCol);
			DrawLine(centre, collectorBend, new Vector2(leadX, innerEndY), symbolCol);

			// Emitter (arrow points in direction of current)
			Vector2 emitterStart = new(barX, -barJoinY);
			Vector2 emitterBend = new(leadX, -bendY);
			DrawLine(centre, emitterStart, emitterBend, symbolCol);
			DrawLine(centre, emitterBend, new Vector2(leadX, -innerEndY), symbolCol);

			Vector2 dir = (emitterBend - emitterStart).normalized;
			Vector2 perp = new(-dir.y, dir.x);
			Vector2 arrowTip = centre + emitterBend - dir * 0.015f;
			Vector2 arrowBase = arrowTip - dir * arrowLength;
			Draw.Triangle(arrowTip, arrowBase - perp * arrowHalfWidth, arrowBase + perp * arrowHalfWidth, symbolCol);

			if (!transistor.ShowPinLabels) return;

			// Pin letters (placed next to the leads, to keep clear of wires connected to the pins)
			const float letterOffset = 0.11f;
			const float letterDst = pinDst - 0.13f;
			DrawLetter("B", centre + new Vector2(-letterDst, letterOffset));
			DrawLetter("C", centre + new Vector2(leadX + letterOffset, letterDst));
			DrawLetter("E", centre + new Vector2(leadX + letterOffset, -letterDst));
		}

		// Warning sign at the top left of the circle
		public static void DrawWarning(Vector2 centre)
		{
			const float outline = 0.03f;
			Vector2 pos = centre + new Vector2(-0.27f, 0.32f);

			DrawTriangle(warningSize + outline, lineCol);
			DrawTriangle(warningSize, warningCol);

			// Exclamation mark
			Draw.Quad(pos + Vector2.up * 0.015f, new Vector2(0.024f, 0.075f), lineCol);
			Draw.Quad(pos + Vector2.down * 0.05f, new Vector2(0.024f, 0.024f), lineCol);

			void DrawTriangle(float size, Color col)
			{
				Vector2 tip = pos + Vector2.up * size;
				Vector2 left = pos + new Vector2(-0.87f, -0.6f) * size;
				Vector2 right = pos + new Vector2(0.87f, -0.6f) * size;
				Draw.Triangle(tip, right, left, col);
			}
		}

		static void DrawLine(Vector2 centre, Vector2 a, Vector2 b, Color col) => Draw.Line(centre + a, centre + b, lineThickness, col);

		static void DrawLetter(string letter, Vector2 pos) => Draw.Text(FontBold, letter, fontSizePinLetter, pos, Anchor.TextCentre, Color.white);
	}
}
