using System;
using DigitalLogicSimEvoMod.Engine;

namespace DigitalLogicSimEvoMod.Description.Types
{
	public enum PanDirection
	{
		Left,
		Right,
		Up,
		Down
	}

	// Keys used for moving the view. Note: key codes are saved in the app settings file
	public struct PanKeyBindings
	{
		public KeyCode Left;
		public KeyCode Right;
		public KeyCode Up;
		public KeyCode Down;

		public static PanKeyBindings Default() =>
			new()
			{
				Left = KeyCode.LeftArrow,
				Right = KeyCode.RightArrow,
				Up = KeyCode.UpArrow,
				Down = KeyCode.DownArrow
			};

		public readonly KeyCode Get(PanDirection direction) =>
			direction switch
			{
				PanDirection.Left => Left,
				PanDirection.Right => Right,
				PanDirection.Up => Up,
				PanDirection.Down => Down,
				_ => throw new ArgumentOutOfRangeException(nameof(direction))
			};

		// Assign key to the given direction. If it's already used for another direction, then the two keys are swapped.
		public void Bind(PanDirection direction, KeyCode key)
		{
			KeyCode keyOld = Get(direction);

			foreach (PanDirection other in Enum.GetValues<PanDirection>())
			{
				if (Get(other) == key) Set(other, keyOld);
			}

			Set(direction, key);
		}

		// Use default keys if bindings are missing (settings saved by an older version) or invalid
		public readonly PanKeyBindings ValidOrDefault()
		{
			bool allBindable = IsBindable(Left) && IsBindable(Right) && IsBindable(Up) && IsBindable(Down);
			bool allDifferent = Left != Right && Left != Up && Left != Down && Right != Up && Right != Down && Up != Down;
			return allBindable && allDifferent ? this : Default();
		}

		// Keys that already do something on their own (such as space, tab, and delete) can't be used
		public static bool IsBindable(KeyCode key) => IsCharacterKey(key) || key is
			KeyCode.LeftArrow or KeyCode.RightArrow or KeyCode.UpArrow or KeyCode.DownArrow or
			KeyCode.Home or KeyCode.End or KeyCode.PageUp or KeyCode.PageDown;

		// Letters and numbers are also used in shortcuts together with modifier keys
		public static bool IsCharacterKey(KeyCode key) => key is >= KeyCode.A and <= KeyCode.Z or >= KeyCode.Alpha0 and <= KeyCode.Alpha9;

		public static string GetKeyName(KeyCode key) =>
			key switch
			{
				KeyCode.LeftArrow => "LEFT",
				KeyCode.RightArrow => "RIGHT",
				KeyCode.UpArrow => "UP",
				KeyCode.DownArrow => "DOWN",
				KeyCode.PageUp => "PG UP",
				KeyCode.PageDown => "PG DN",
				_ when IsCharacterKey(key) => char.ToUpperInvariant((char)key).ToString(),
				_ => key.ToString().ToUpperInvariant()
			};

		void Set(PanDirection direction, KeyCode key)
		{
			if (direction == PanDirection.Left) Left = key;
			else if (direction == PanDirection.Right) Right = key;
			else if (direction == PanDirection.Up) Up = key;
			else Down = key;
		}
	}
}
