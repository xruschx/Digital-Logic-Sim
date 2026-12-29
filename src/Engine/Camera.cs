namespace DigitalLogicSimEvoMod.Engine
{
	// Orthographic 2D camera
	public class Camera
	{
		public static readonly Camera main = new();

		public Vector2 position;
		public float orthographicSize = 5; // half of the view height (in world units)
		public Color backgroundColor = Color.black;

		public static float aspect => Screen.width / (float)Screen.height;

		// Number of world units covered by a single pixel
		public float WorldUnitsPerPixel => orthographicSize * 2 / Screen.height;

		// Screen-space origin is in the bottom left
		public Vector2 ScreenToWorldPoint(Vector2 screenPos) => position + (screenPos - Screen.Size / 2) * WorldUnitsPerPixel;
	}
}
