using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Platform;

namespace DigitalLogicSimEvoMod.Seb.Helpers.Input.Source
{
	// Reads input from the Digital Logic Sim Evo Mod window
	public class DigitalLogicSimEvoModInputSource : IInputSource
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
