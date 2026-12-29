using DigitalLogicSimEvoMod.Engine;

namespace DigitalLogicSimEvoMod.Seb.Helpers.Input.Source
{
	// Doesn't report any input, and the mouse always stays at the same position
	public sealed class BlockedInputSource(Vector2 mousePosition) : IInputSource
	{
		public Vector2 MousePosition => mousePosition;
		public bool AnyKeyOrMouseDownThisFrame => false;
		public bool AnyKeyOrMouseHeldThisFrame => false;
		public string InputString => string.Empty;
		public Vector2 MouseScrollDelta => Vector2.zero;

		public bool IsKeyDownThisFrame(KeyCode key) => false;
		public bool IsKeyUpThisFrame(KeyCode key) => false;
		public bool IsKeyHeld(KeyCode key) => false;
	}
}
