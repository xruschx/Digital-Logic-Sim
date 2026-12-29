namespace DigitalLogicSimEvoMod.Engine
{
	// Note: values of letter and number keys match their (lowercase) character codes. SimKeyboardHelper depends on this.
	public enum KeyCode
	{
		None = 0,
		Backspace = 8,
		Tab = 9,
		Return = 13,
		Escape = 27,
		Space = 32,
		Plus = 43, // key with '+' on it (this is the '=' key on many layouts)
		Minus = 45,

		Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,

		A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,

		Delete = 127,
		KeypadMinus = 269,
		KeypadPlus = 270,
		KeypadEnter = 271,

		UpArrow = 273,
		DownArrow = 274,
		RightArrow = 275,
		LeftArrow = 276,

		Home = 278,
		End = 279,
		PageUp = 280,
		PageDown = 281,

		F7 = 288,
		F8 = 289,

		RightShift = 303,
		LeftShift = 304,
		RightControl = 305,
		LeftControl = 306,
		RightAlt = 307,
		LeftAlt = 308,

		// Command key on macOS, Windows key on other platforms
		RightCommand = 309,
		LeftCommand = 310,

		Mouse0 = 323,
		Mouse1 = 324,
		Mouse2 = 325
	}
}
