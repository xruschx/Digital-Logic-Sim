using DLS.Description;
using DLS.DigitalLogicSim;
using DLS.Simulation.Electrical;
using Seb.Engine;
using Seb.Vis;
using static DLS.Graphics.DrawSettings;

namespace DLS.Graphics
{
	// Layout and drawing of the VCC and GND circuit symbols (used instead of the regular chip body).
	// VCC has its pin at the bottom, and GND at the top (unless rotated).
	public static class PowerSymbol
	{
		const float pinDst = GridSize * 2;
		const float lineThickness = 0.016f; // distance from centre of line to its edge

		// Triangle (VCC)
		const float triangleBaseY = 0.01f;
		const float triangleTipY = 0.24f;
		const float triangleHalfWidth = 0.14f;
		const float textDst = 0.42f;
		const float textDstSideways = 0.29f;
		const float textHeight = 0.2f;
		const float textLineSpacing = 0.2f;

		// Bars (GND)
		const float firstBarY = -0.02f;
		const float barSpacing = 0.085f;

		static readonly string supplyVoltageText = $"+{Net.SupplyVoltage}[V]"; // no space, since it would be too wide in the monospaced font
		static readonly float[] barHalfWidths = [0.17f, 0.11f, 0.05f];
		public static readonly Color DefaultColour = new(0.95f, 0.97f, 0.98f);

		public static readonly Vector2 Size = new(GridSize * 3, GridSize * 4);

		public static bool IsPowerType(ChipType type) => type is ChipType.VCC or ChipType.GND;

		// Direction in which the pin faces (before rotation)
		public static Vector2 PinDir(ChipType type) => type == ChipType.VCC ? Vector2.down : Vector2.up;

		public static Vector2 PinPos(ChipType type) => PinDir(type) * pinDst;

		public static void DrawBody(SubChipInstance chip)
		{
			if (chip.ChipType == ChipType.VCC) DrawVCC(chip);
			else DrawGND(chip);
		}

		static void DrawVCC(SubChipInstance chip)
		{
			Vector2 left = new(-triangleHalfWidth, triangleBaseY);
			Vector2 right = new(triangleHalfWidth, triangleBaseY);
			Vector2 tip = new(0, triangleTipY);

			DrawLine(chip, PinPos(ChipType.VCC), new Vector2(0, triangleBaseY));
			DrawLine(chip, left, right);
			DrawLine(chip, left, tip);
			DrawLine(chip, right, tip);

			// Two lines of text, which always stay upright, next to the tip of the triangle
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

		static void DrawGND(SubChipInstance chip)
		{
			DrawLine(chip, PinPos(ChipType.GND), new Vector2(0, firstBarY));

			for (int i = 0; i < barHalfWidths.Length; i++)
			{
				float y = firstBarY - barSpacing * i;
				DrawLine(chip, new Vector2(-barHalfWidths[i], y), new Vector2(barHalfWidths[i], y));
			}
		}

		static void DrawLine(SubChipInstance chip, Vector2 a, Vector2 b)
		{
			Draw.Line(chip.Position + chip.ApplyRotation(a), chip.Position + chip.ApplyRotation(b), lineThickness, chip.Colour);
		}
	}
}
