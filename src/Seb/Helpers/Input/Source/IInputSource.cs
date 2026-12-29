using DigitalLogicSimEvoMod.Engine;

namespace DigitalLogicSimEvoMod.Seb.Helpers.Input.Source
{
	public interface IInputSource
	{
		Vector2 MousePosition { get; }

		bool AnyKeyOrMouseDownThisFrame { get; }
		bool AnyKeyOrMouseHeldThisFrame { get; }

		string InputString { get; }
		Vector2 MouseScrollDelta { get; }
		bool IsKeyDownThisFrame(KeyCode key);
		bool IsKeyUpThisFrame(KeyCode key);
		bool IsKeyHeld(KeyCode key);

		bool IsMouseDownThisFrame(MouseButton button) => IsKeyDownThisFrame(GetMouseKeyCode(button));
		bool IsMouseUpThisFrame(MouseButton button) => IsKeyUpThisFrame(GetMouseKeyCode(button));
		bool IsMouseHeld(MouseButton button) => IsKeyHeld(GetMouseKeyCode(button));


		static KeyCode GetMouseKeyCode(MouseButton mouseButton) => KeyCode.Mouse0 + (int)mouseButton;
	}
}