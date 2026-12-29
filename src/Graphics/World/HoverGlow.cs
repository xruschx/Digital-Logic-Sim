using DigitalLogicSimEvoMod.Interaction.Interfaces;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.SebVis;

namespace DigitalLogicSimEvoMod.Graphics.World
{
	// Subtle glow around the element which is currently under the mouse (must be drawn before the element itself)
	public static class HoverGlow
	{
		public const float Size = 0.03f; // distance by which the glow extends past the element
		public const int NumSteps = 5;

		const float stepAlpha = 0.055f;
		const float bodyBrightenAmount = 0.12f;

		static IInteractable highlightedElement;

		public static void SetHighlightedElement(IInteractable element) => highlightedElement = element;

		public static bool IsHighlighted(IInteractable element) => highlightedElement != null && highlightedElement == element;

		// Colour for the body of the given element (slightly brighter if it's highlighted)
		public static Color BodyColour(IInteractable element, Color col)
		{
			return IsHighlighted(element) ? Color.Lerp(col, new Color(1, 1, 1, col.a), bodyBrightenAmount) : col;
		}

		public static void DrawAroundBox(Vector2 centre, Vector2 size)
		{
			for (int i = 0; i < NumSteps; i++)
			{
				Draw.Quad(centre, size + Vector2.one * (StepSize(i) * 2), new Color(1, 1, 1, stepAlpha));
			}
		}

		public static void DrawAroundCircle(Vector2 centre, float radius)
		{
			for (int i = 0; i < NumSteps; i++)
			{
				Draw.Point(centre, radius + StepSize(i), new Color(1, 1, 1, stepAlpha));
			}
		}

		// Distance by which the given step extends past the element (from largest to smallest)
		public static float StepSize(int step) => Size * (NumSteps - step) / NumSteps;

		// Glow around shapes made up of overlapping lines can't be transparent, since the overlapping parts would be brighter.
		// So, this is the opaque colour which looks the same in front of the background.
		public static Color OpaqueStepColour(int step)
		{
			return Color.Lerp(DrawSettings.ActiveTheme.BackgroundCol, Color.white, 1 - Mathf.Pow(1 - stepAlpha, step + 1));
		}
	}
}
