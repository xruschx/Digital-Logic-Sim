using System;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers;
using DigitalLogicSimEvoMod.Seb.SebVis;
using DigitalLogicSimEvoMod.Seb.Types;
using DigitalLogicSimEvoMod.Simulation;
using DigitalLogicSimEvoMod.Simulation.BuiltinChips;
using DigitalLogicSimEvoMod.Simulation.Lcd;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Graphics.World
{
	// Layout and drawing of the LCD module (used instead of the regular chip body).
	// Proportions are from section 8 of the datasheet (contour drawing), where the distance between two pins is 2.54 mm.
	public static class LcdModule
	{
		const float unitsPerMillimetre = pinSpacing / 2.54f;

		// ---- Circuit board ----
		const float cornerRadius = 0.12f;
		const float holeInset = 0.22f;
		const float holeRadius = 0.12f;
		const float holeRingThickness = 0.045f;

		// ---- Pins ----
		const float pinSpacing = GridSize * 2;
		const float pinInsetY = PinRadius + 0.015f; // as close as possible to the edge of the board
		const float firstInputX = GridSize * 5;
		const float firstOutputX = GridSize * 43;
		const int firstInputID = 3;
		const int firstOutputID = LcdChip.OutputID + 7;
		const float pinHoleRadius = PinRadius * 0.6f;
		const float pinLabelFontSize = 0.135f;
		const float pinLabelOffset = PinRadius + 0.05f;

		// ---- Display ----
		const float displayInsetTop = 1f;
		const float displayInsetBottom = 0.3f;
		const float shadowSize = 0.06f;
		const float screenWidth = 66 * unitsPerMillimetre;
		const float screenHeight = 17 * unitsPerMillimetre;
		const float screenCornerRadius = 0.12f;
		const float dotPitchX = 0.6f * unitsPerMillimetre;
		const float dotPitchY = 0.7f * unitsPerMillimetre;
		const float dotGap = 0.05f * unitsPerMillimetre;
		const float characterPitchX = 3.55f * unitsPerMillimetre;
		const float characterPitchY = 5.95f * unitsPerMillimetre;
		const float blinkPhaseDuration = 0.38f; // seconds

		static readonly Color outlineCol = new(0.25f, 0.56f, 0.85f);
		static readonly Color pinRingCol = new(0.85f, 0.68f, 0.25f);
		static readonly Color bezelCol = new(0.2f, 0.2f, 0.2f);
		static readonly Color screenCol = new(0.11f, 0.165f, 0.275f);
		static readonly Color screenColBacklight = new(0.1f, 0.25f, 0.78f);
		static readonly Color dotCol = new(0.56f, 0.64f, 0.76f);
		static readonly Color dotColBacklight = new(0.95f, 0.98f, 1);
		static readonly Color dotColUnlit = new(1, 1, 1, 0.045f);

		public static readonly Color DefaultColour = new(0.314f, 0.643f, 0.412f);
		// Height is such that the pins are aligned to the grid relative to the centre (so that they stay on the grid when rotated)
		public static readonly Vector2 Size = new(GridSize * 64, (GridSize * 14 + pinInsetY) * 2);
		public static readonly Vector2 DisplaySize = new(GridSize * 56, Size.y - displayInsetTop - displayInsetBottom);
		public static readonly Vector2 DisplayPosition = new(0, (displayInsetBottom - displayInsetTop) / 2);

		// Position of pin relative to the centre of the module (before rotation)
		public static Vector2 GetPinPos(int pinID)
		{
			bool isOutput = pinID >= firstOutputID;
			float x = isOutput ? firstOutputX + (pinID - firstOutputID) * pinSpacing : firstInputX + (pinID - firstInputID) * pinSpacing;
			return new Vector2(x - Size.x / 2, Size.y / 2 - pinInsetY);
		}

		public static void DrawBoard(SubChipInstance module)
		{
			Vector2 pos = module.Position;
			if (HoverGlow.IsHighlighted(module)) HoverGlow.DrawAroundBox(pos, module.Size + Vector2.one * ChipOutlineWidth);
			DrawRoundedQuad(pos, module.Size + Vector2.one * ChipOutlineWidth, cornerRadius + ChipOutlineWidth / 2, outlineCol);
			DrawRoundedQuad(pos, module.Size, cornerRadius, HoverGlow.BodyColour(module, module.Colour));

			for (int i = 0; i < 4; i++)
			{
				float x = (Size.x / 2 - holeInset) * ((i & 1) * 2 - 1);
				float y = (Size.y / 2 - holeInset) * ((i & 2) - 1);
				Vector2 holePos = pos + module.ApplyRotation(new Vector2(x, y));
				Draw.Point(holePos, holeRadius + holeRingThickness, outlineCol);
				Draw.Point(holePos, holeRadius, Color.white);
			}

			Color shadowCol = Color.Lerp(module.Colour, Color.black, 0.35f);
			DrawRoundedQuad(pos + module.ApplyRotation(DisplayPosition), RotateSize(DisplaySize, module.Rotation) + Vector2.one * (shadowSize * 2), shadowSize, shadowCol);

			// Labels are never drawn upside down
			int labelRotation = (module.Rotation + 1) % 4;
			bool flipLabels = labelRotation == 2;
			if (flipLabels) labelRotation = 0;
			Anchor labelAnchor = flipLabels ? Anchor.TextCentreRight : Anchor.TextCentreLeft;

			foreach (PinInstance pin in module.AllPins)
			{
				Vector2 labelPos = pin.GetWorldPos() - pin.ForwardDir * pinLabelOffset;
				Draw.TextRotated(FontBold, pin.Name, pinLabelFontSize, labelPos, labelAnchor, Color.white, labelRotation);
			}
		}

		// Hole is filled in if a wire is connected to the pin. (Highlight colour is null if the mouse is not over the pin)
		public static void DrawPin(Vector2 pos, bool isConnected, Color? highlightCol)
		{
			Color holeCol = highlightCol ?? (isConnected ? Color.black : Color.white);
			Draw.Point(pos, PinRadius, pinRingCol);
			Draw.Point(pos, pinHoleRadius, holeCol);
		}

		// Draw the display (scale is its width before rotation, which is given in clockwise quarter turns). Nothing is displayed if sim is null.
		public static Bounds2D DrawDisplay(Vector2 centre, float scaleWorld, int rotation, SimChip sim)
		{
			float scale = scaleWorld / DisplaySize.x;
			Vector2 size = RotateSize(DisplaySize * scale, rotation);
			Vector2 screenSize = RotateSize(new Vector2(screenWidth, screenHeight) * scale, rotation);
			bool hasBacklight = sim != null && LcdChip.IsBacklightOn(sim);

			Draw.Quad(centre, size, bezelCol);
			DrawRoundedQuad(centre, screenSize, screenCornerRadius * scale, hasBacklight ? screenColBacklight : screenCol);

			if (sim != null && LcdChip.HasContrast(sim)) DrawCharacters(centre, scale, rotation, sim, hasBacklight);

			return Bounds2D.CreateFromCentreAndSize(centre, size);
		}

		static void DrawCharacters(Vector2 centre, float scale, int rotation, SimChip sim, bool hasBacklight)
		{
			Color litCol = hasBacklight ? dotColBacklight : dotCol;
			bool blinkPhase = (int)(Time.time / blinkPhaseDuration) % 2 == 1;

			Vector2 dotPitch = new Vector2(dotPitchX, dotPitchY) * scale;
			Vector2 dotSize = dotPitch - Vector2.one * (dotGap * scale);
			Vector2 characterSize = new Vector2(dotPitchX * LcdController.DotsPerRow, dotPitchY * LcdController.RowsPerCharacter) * scale;
			Vector2 characterPitch = new Vector2(characterPitchX, characterPitchY) * scale;
			Vector2 firstCharacterCentre = new Vector2(-(LcdController.NumColumns - 1) * characterPitch.x, (LcdController.NumLines - 1) * characterPitch.y) / 2;

			Vector2 dotSizeRotated = RotateSize(dotSize, rotation);
			Vector2 characterSizeRotated = RotateSize(characterSize, rotation);
			Span<uint> rows = stackalloc uint[LcdController.RowsPerCharacter];

			for (int line = 0; line < LcdController.NumLines; line++)
			{
				for (int column = 0; column < LcdController.NumColumns; column++)
				{
					Vector2 characterCentre = firstCharacterCentre + new Vector2(column * characterPitch.x, -line * characterPitch.y);
					Vector2 firstDot = characterCentre + new Vector2(dotPitch.x - characterSize.x, characterSize.y - dotPitch.y) / 2;
					if (hasBacklight) Draw.Quad(ToWorld(characterCentre), characterSizeRotated, dotColUnlit);

					LcdController.GetCharacterDots(sim.InternalState, line, column, blinkPhase, rows);

					for (int y = 0; y < rows.Length; y++)
					{
						for (int x = 0; x < LcdController.DotsPerRow; x++)
						{
							bool isLit = ((rows[y] >> (LcdController.DotsPerRow - 1 - x)) & 1) != 0;
							if (isLit) Draw.Quad(ToWorld(firstDot + new Vector2(x * dotPitch.x, -y * dotPitch.y)), dotSizeRotated, litCol);
						}
					}
				}
			}

			Vector2 ToWorld(Vector2 offset) => centre + Maths.RotateClockwise(offset, rotation);
		}

		static Vector2 RotateSize(Vector2 size, int rotation) => rotation % 2 == 0 ? size : new Vector2(size.y, size.x);

		static void DrawRoundedQuad(Vector2 centre, Vector2 size, float radius, Color col)
		{
			Draw.Quad(centre, new Vector2(size.x - radius * 2, size.y), col);
			Draw.Quad(centre, new Vector2(size.x, size.y - radius * 2), col);

			Vector2 cornerOffset = size / 2 - Vector2.one * radius;
			Draw.Point(centre + cornerOffset, radius, col);
			Draw.Point(centre - cornerOffset, radius, col);
			Draw.Point(centre + new Vector2(cornerOffset.x, -cornerOffset.y), radius, col);
			Draw.Point(centre + new Vector2(-cornerOffset.x, cornerOffset.y), radius, col);
		}
	}
}
