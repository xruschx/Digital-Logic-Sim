using Seb.Engine;

namespace DLS.Graphics
{
	// Explosion with an exclamation mark, displayed on components which have been damaged by too much current
	public static class DamageIcon
	{
		const int numGradientSteps = 8;
		const float innermostScale = 0.3f;

		// Shapes are defined in a coordinate system with y pointing down, and are scaled to the requested size when drawn
		const float designSize = 350;
		static readonly Vector2 designCentre = new(160, 175);

		// Alternates between the tips of the explosion, and the corners in between them
		static readonly Vector2[] explosionPoints =
		[
			new(37, 0), new(140, 92), new(198, 24), new(209, 99), new(320, 76), new(242, 167), new(311, 201), new(240, 222),
			new(297, 316), new(197, 262), new(187, 349), new(140, 273), new(24, 296), new(80, 205), new(0, 182), new(78, 131)
		];

		static readonly Color outerCol = new(0.99f, 0.26f, 0f);
		static readonly Color innerCol = new(1f, 0.8f, 0.02f);
		static readonly Color markOutlineCol = new(1f, 0.93f, 0.35f);

		public static void Draw(Vector2 centre, float size)
		{
			// Colour gradient from the tips to the centre
			for (int i = 0; i < numGradientSteps; i++)
			{
				float t = i / (numGradientSteps - 1f);
				DrawExplosion(Mathf.Lerp(1, innermostScale, t), Color.Lerp(outerCol, innerCol, t));
			}

			// Exclamation mark
			DrawTrapezoid(105, 188, 29, 25, markOutlineCol);
			DrawTrapezoid(188, 243, 27.5f, 27.5f, markOutlineCol);
			DrawTrapezoid(116, 188, 18, 14, Color.white);
			DrawTrapezoid(200, 232, 16.5f, 16.5f, Color.white);

			void DrawExplosion(float scale, Color col)
			{
				for (int i = 0; i < explosionPoints.Length; i++)
				{
					Vector2 a = designCentre + (explosionPoints[i] - designCentre) * scale;
					Vector2 b = designCentre + (explosionPoints[(i + 1) % explosionPoints.Length] - designCentre) * scale;
					Seb.Vis.Draw.Triangle(ToWorld(designCentre), ToWorld(a), ToWorld(b), col);
				}
			}

			void DrawTrapezoid(float top, float bottom, float topHalfWidth, float bottomHalfWidth, Color col)
			{
				Vector2 topLeft = ToWorld(new Vector2(designCentre.x - topHalfWidth, top));
				Vector2 topRight = ToWorld(new Vector2(designCentre.x + topHalfWidth, top));
				Vector2 bottomLeft = ToWorld(new Vector2(designCentre.x - bottomHalfWidth, bottom));
				Vector2 bottomRight = ToWorld(new Vector2(designCentre.x + bottomHalfWidth, bottom));
				Seb.Vis.Draw.Triangle(topLeft, topRight, bottomRight, col);
				Seb.Vis.Draw.Triangle(topLeft, bottomRight, bottomLeft, col);
			}

			Vector2 ToWorld(Vector2 point)
			{
				Vector2 offset = (point - designCentre) * (size / designSize);
				return centre + new Vector2(offset.x, -offset.y);
			}
		}
	}
}
