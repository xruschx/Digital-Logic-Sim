using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Seb.Helpers;
using DigitalLogicSimEvoMod.Seb.SebVis;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Graphics.World
{
	// Drawing of the logic gates as ANSI/IEEE circuit symbols (used instead of the regular chip body).
	// Positions are relative to the centre of the chip.
	public static class LogicGateSymbol
	{
		const float lineThickness = 0.014f; // distance from centre of line to its edge

		// Body of the gate (without the bubble)
		const float left = -0.36f;
		const float right = 0.34f;
		const float halfHeight = 0.36f;
		const float notHalfHeight = 0.3f;
		const float backCurveDepth = 0.12f; // distance by which the back of OR-type gates curves inwards
		const float xorGap = 0.085f; // distance between the two curves at the back of XOR-type gates
		const float bubbleRadius = 0.06f;

		// Letters next to the pins
		const float fontSizePinLetter = 0.16f;
		const float letterX = 0.54f;
		const float letterOffsetY = 0.13f;

		// Name of the gate inside of the body
		const float fontSizeName = 0.165f;
		const float blackNameLuminance = 0.75f; // names are white, except on very bright bodies (where white would be unreadable)

		const int curveResolution = 32;

		static readonly Color lineCol = new(0.13f, 0.14f, 0.15f);

		static readonly Vector2 bubblePos = new(right + bubbleRadius, 0);

		// Outlines of the different bodies (all points must be visible from the centre)
		static readonly Vector2[] andBody = CreateAndBody();
		static readonly Vector2[] orBody = CreateOrBody();
		static readonly Vector2[] notBody = [new(left, notHalfHeight), new(right, 0), new(left, -notHalfHeight)];

		// Wires leading from the pins to the body (drawn beneath the pins)
		public static void DrawLeads(SubChipInstance gate)
		{
			foreach (PinInstance pin in gate.InputPins)
			{
				Vector2 pinPos = pin.GetWorldPos();
				Draw.Line(pinPos, new Vector2(gate.Position.x + BackX(gate.ChipType, pinPos.y - gate.Position.y), pinPos.y), lineThickness, lineCol);
			}

			Draw.Line(gate.OutputPins[0].GetWorldPos(), gate.Position + new Vector2(right, 0), lineThickness, lineCol);
		}

		public static void DrawBody(SubChipInstance gate)
		{
			Vector2 centre = gate.Position;
			Vector2[] body = GetBody(gate.ChipType);
			Color bodyCol = HoverGlow.BodyColour(gate, gate.Colour);

			for (int i = 0; i < body.Length; i++)
			{
				Draw.Triangle(centre, centre + body[i], centre + body[(i + 1) % body.Length], bodyCol);
			}

			DrawOutline(gate, lineThickness, lineCol);
			if (HasBubble(gate.ChipType)) Draw.Point(centre + bubblePos, bubbleRadius - lineThickness, Color.white);

			if (Project.ActiveProject.ShowGateNames) DrawName(gate);
			if (gate.ShowPinLabels) DrawLetters(gate);
		}

		static void DrawName(SubChipInstance gate)
		{
			// The bodies aren't symmetrical, so the space for the name isn't in the centre
			float offsetX = gate.ChipType switch
			{
				ChipType.And or ChipType.Nand => -0.03f,
				ChipType.Not => -0.13f,
				_ => 0
			};

			Color col = ColHelper.ShouldUseBlackText(gate.Colour, blackNameLuminance) ? Color.black : Color.white;
			Draw.Text(FontBold, gate.Description.Name, fontSizeName, gate.Position + new Vector2(offsetX, 0), Anchor.TextCentre, col);
		}

		public static void DrawGlow(SubChipInstance gate)
		{
			for (int i = 0; i < HoverGlow.NumSteps; i++)
			{
				DrawOutline(gate, lineThickness + HoverGlow.StepSize(i), HoverGlow.OpaqueStepColour(i));
			}
		}

		// Outline of the body, as well as the additional curve and the bubble (if it has them)
		static void DrawOutline(SubChipInstance gate, float thickness, Color col)
		{
			Vector2 centre = gate.Position;
			Vector2[] body = GetBody(gate.ChipType);

			for (int i = 0; i < body.Length; i++)
			{
				Draw.Line(centre + body[i], centre + body[(i + 1) % body.Length], thickness, col);
			}

			if (IsXorType(gate.ChipType))
			{
				for (int i = 0; i < curveResolution; i++)
				{
					Draw.Line(centre + BackCurvePoint(i) + Vector2.left * xorGap, centre + BackCurvePoint(i + 1) + Vector2.left * xorGap, thickness, col);
				}
			}

			if (HasBubble(gate.ChipType)) Draw.Point(centre + bubblePos, bubbleRadius + thickness, col);
		}

		static Vector2[] GetBody(ChipType type) => type switch
		{
			ChipType.And or ChipType.Nand => andBody,
			ChipType.Not => notBody,
			_ => orBody
		};

		static bool HasBubble(ChipType type) => type is ChipType.Nand or ChipType.Not or ChipType.Nor or ChipType.Xnor;

		// Letters are above the leads, except for the bottom input (where it is below, so that there's enough space between them)
		static void DrawLetters(SubChipInstance gate)
		{
			foreach (PinInstance pin in gate.AllPins)
			{
				float offsetY = pin.LocalPosY < 0 ? -letterOffsetY : letterOffsetY;
				Vector2 pos = gate.Position + new Vector2(pin.IsSourcePin ? letterX : -letterX, pin.LocalPosY + offsetY);
				Draw.Text(FontBold, pin.Name, fontSizePinLetter, pos, Anchor.TextCentre, Color.white);
			}
		}

		static bool IsXorType(ChipType type) => type is ChipType.Xor or ChipType.Xnor;

		// Position at which an input meets the body
		static float BackX(ChipType type, float y)
		{
			if (type is ChipType.And or ChipType.Nand or ChipType.Not) return left;
			return BackCurveX(y) - (IsXorType(type) ? xorGap : 0);
		}

		static float BackCurveX(float y)
		{
			float t = y / halfHeight;
			return left + backCurveDepth * (1 - t * t);
		}

		// From bottom to top
		static Vector2 BackCurvePoint(int i)
		{
			float y = Mathf.Lerp(-halfHeight, halfHeight, i / (float)curveResolution);
			return new Vector2(BackCurveX(y), y);
		}

		// Rectangle with a semicircle on the right
		static Vector2[] CreateAndBody()
		{
			Vector2[] points = new Vector2[curveResolution + 3];
			points[0] = new Vector2(left, -halfHeight);
			points[1] = new Vector2(left, halfHeight);

			for (int i = 0; i <= curveResolution; i++)
			{
				float angle = Mathf.PI * (0.5f - i / (float)curveResolution);
				points[i + 2] = new Vector2(right - halfHeight + Mathf.Cos(angle) * halfHeight, Mathf.Sin(angle) * halfHeight);
			}

			return points;
		}

		// Curved back, with the top and bottom curving towards the tip on the right
		static Vector2[] CreateOrBody()
		{
			Vector2[] points = new Vector2[curveResolution * 3];
			Vector2 top = new(left, halfHeight);
			Vector2 control = new(left + (right - left) * 0.6f, halfHeight);
			Vector2 tip = new(right, 0);

			for (int i = 0; i < curveResolution; i++)
			{
				points[i] = BackCurvePoint(i);
				points[curveResolution + i] = SideCurvePoint(i);
				Vector2 mirrored = SideCurvePoint(curveResolution - i);
				points[curveResolution * 2 + i] = new Vector2(mirrored.x, -mirrored.y);
			}

			return points;

			Vector2 SideCurvePoint(int i)
			{
				float t = i / (float)curveResolution;
				return Vector2.Lerp(Vector2.Lerp(top, control, t), Vector2.Lerp(control, tip, t), t);
			}
		}
	}
}
