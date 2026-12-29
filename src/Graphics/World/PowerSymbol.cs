using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis;
using DigitalLogicSimEvoMod.Simulation.Electrical;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Graphics.World
{
	// Layout and drawing of the VCC and GND circuit symbols (used instead of the regular chip body).
	// VCC has its pin at the bottom, and GND at the top (unless rotated).
	public static class PowerSymbol
	{
		const float pinDst = GridSize * 2;
		const float lineThickness = 0.016f; // distance from centre of line to its edge

		// Triangle (VCC)
		const float triangleBaseY = 0.01f;
		const float triangleTipY = 0.3f;
		const float triangleHalfWidth = 0.175f;
		const float textDst = 0.48f;
		const float textDstSideways = 0.35f;
		const float textHeight = 0.2f;
		const float textLineSpacing = 0.2f;

		// Bars (GND)
		const float firstBarY = -0.02f;
		const float barSpacing = 0.1f;

		static readonly string supplyVoltageText = $"+{Net.SupplyVoltage}[V]"; // no space, since it would be too wide in the monospaced font
		static readonly float[] barHalfWidths = [0.21f, 0.135f, 0.06f];
		public static readonly Color DefaultColour = new(0.95f, 0.97f, 0.98f);

		public static readonly Vector2 Size = new(GridSize * 4, GridSize * 5);

		public static bool IsPowerType(ChipType type) => type is ChipType.VCC or ChipType.GND;

		// Direction in which the pin faces (before rotation)
		public static Vector2 PinDir(ChipType type) => type == ChipType.VCC ? Vector2.down : Vector2.up;

		public static Vector2 PinPos(ChipType type) => PinDir(type) * pinDst;

		public static void DrawBody(SubChipInstance chip)
		{
			if (HoverGlow.IsHighlighted(chip))
			{
				// (ends before the pin, so that it doesn't cover the wires connected to it)
				for (int i = 0; i < HoverGlow.NumSteps; i++)
				{
					DrawLines(chip, pinDst - HoverGlow.Size, lineThickness + HoverGlow.StepSize(i), HoverGlow.OpaqueStepColour(i));
				}
			}

			DrawLines(chip, pinDst, lineThickness, HoverGlow.BodyColour(chip, chip.Colour));
			if (chip.ChipType == ChipType.VCC) DrawVCCText(chip);
		}

		static void DrawLines(SubChipInstance chip, float leadLength, float thickness, Color col)
		{
			Vector2 leadEnd = PinDir(chip.ChipType) * leadLength;

			if (chip.ChipType == ChipType.VCC)
			{
				Vector2 left = new(-triangleHalfWidth, triangleBaseY);
				Vector2 right = new(triangleHalfWidth, triangleBaseY);
				Vector2 tip = new(0, triangleTipY);

				DrawLine(leadEnd, new Vector2(0, triangleBaseY));
				DrawLine(left, right);
				DrawLine(left, tip);
				DrawLine(right, tip);
			}
			else
			{
				DrawLine(leadEnd, new Vector2(0, firstBarY));

				for (int i = 0; i < barHalfWidths.Length; i++)
				{
					float y = firstBarY - barSpacing * i;
					DrawLine(new Vector2(-barHalfWidths[i], y), new Vector2(barHalfWidths[i], y));
				}
			}

			void DrawLine(Vector2 a, Vector2 b)
			{
				Draw.Line(chip.Position + chip.ApplyRotation(a), chip.Position + chip.ApplyRotation(b), thickness, col);
			}
		}

		// Two lines of text, which always stay upright, next to the tip of the triangle
		static void DrawVCCText(SubChipInstance chip)
		{
			Vector2 tipDir = chip.ApplyRotation(Vector2.up);
			Anchor anchor = chip.Rotation switch
			{
				1 => Anchor.TextCentreLeft,
				3 => Anchor.TextCentreRight,
				_ => Anchor.TextCentre
			};
			Vector2 textPos = chip.Position + tipDir * (chip.IsSideways ? textDstSideways : textDst + textLineSpacing / 2);
			Vector2 lineOffset = Vector2.up * (textLineSpacing / 2);
			Draw.Text(FontBold, "Vcc", textHeight, textPos + lineOffset, anchor, Color.white);
			Draw.Text(FontBold, supplyVoltageText, textHeight, textPos - lineOffset, anchor, Color.white);
		}
	}
}
