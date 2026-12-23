using DLS.Platform;
using Seb.Engine;

namespace Seb.Helpers.InputHandling
{
	// Reads input from the Digital Logic Sim window
	public class DigitalLogicSimInputSource : IInputSource
	{
		public Vector2 MousePosition => InputState.MousePosition;

		public bool IsKeyDownThisFrame(KeyCode key) => InputState.IsDown(key);
		public bool IsKeyUpThisFrame(KeyCode key) => InputState.IsUp(key);
		public bool IsKeyHeld(KeyCode key) => InputState.IsHeld(key);
		public bool AnyKeyOrMouseDownThisFrame => InputState.AnyDown;
		public bool AnyKeyOrMouseHeldThisFrame => InputState.AnyHeld;
		public string InputString => InputState.Text;
		public Vector2 MouseScrollDelta => InputState.ScrollDelta;
	}
}
