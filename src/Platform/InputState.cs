using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using DigitalLogicSimEvoMod.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Vector2 = DigitalLogicSimEvoMod.Engine.Vector2;

namespace DigitalLogicSimEvoMod.Platform
{
	// Collects input events from the window, and turns them into per-frame input state.
	// Events are used (rather than comparing the state of devices between frames) so that very quick presses can't be missed.
	static unsafe class InputState
	{
		static readonly HashSet<KeyCode> held = [];
		static readonly HashSet<KeyCode> down = [];
		static readonly HashSet<KeyCode> up = [];
		static readonly HashSet<Keys> heldRaw = [];

		// Events are received while the window is processing messages (before the start of a frame), so are queued up here
		static readonly List<(KeyCode key, bool isDown)> pendingKeys = [];
		static readonly StringBuilder pendingText = new();
		static Vector2 pendingScroll;
		static bool pendingAnyDown;

		public static Vector2 MousePosition { get; private set; }
		public static Vector2 ScrollDelta { get; private set; }
		public static string Text { get; private set; } = string.Empty;
		public static bool AnyDown { get; private set; }
		public static bool AnyHeld => held.Count > 0 || down.Count > 0 || heldRaw.Count > 0;

		public static bool IsDown(KeyCode key) => down.Contains(key);
		public static bool IsUp(KeyCode key) => up.Contains(key);
		public static bool IsHeld(KeyCode key) => held.Contains(key) || down.Contains(key);

		public static void Init(GameWindow window)
		{
			window.KeyDown += (_, e) =>
			{
				if (!heldRaw.Add(e.Key)) return; // ignore key repeat
				pendingAnyDown = true;
				KeyCode key = Map(e.Key);
				if (key != KeyCode.None) pendingKeys.Add((key, true));
			};
			window.KeyUp += (_, e) =>
			{
				heldRaw.Remove(e.Key);
				KeyCode key = Map(e.Key);
				if (key != KeyCode.None) pendingKeys.Add((key, false));
			};
			window.TextInput += (_, e) => pendingText.Append(e.Character);

			Sdl.SDL_AddEventWatch(&OnSdlEvent, IntPtr.Zero);
		}

		[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
		static int OnSdlEvent(IntPtr userData, Sdl.Event* e)
		{
			if (e->type is Sdl.EventMouseButtonDown or Sdl.EventMouseButtonUp)
			{
				bool isDown = e->type == Sdl.EventMouseButtonDown;
				KeyCode key = e->button switch
				{
					1 => KeyCode.Mouse0,
					2 => KeyCode.Mouse2,
					3 => KeyCode.Mouse1,
					_ => KeyCode.None
				};

				if (key != KeyCode.None)
				{
					pendingKeys.Add((key, isDown));
					pendingAnyDown |= isDown;
				}
			}
			else if (e->type == Sdl.EventMouseWheel)
			{
				pendingScroll += new Vector2(e->wheelPreciseX, e->wheelPreciseY);
			}

			return 0;
		}

		public static void BeginFrame()
		{
			down.Clear();
			up.Clear();

			foreach ((KeyCode key, bool isDown) in pendingKeys)
			{
				if (isDown)
				{
					if (held.Add(key)) down.Add(key);
				}
				else if (held.Remove(key)) up.Add(key);
			}

			Text = pendingText.Length > 0 ? pendingText.ToString() : string.Empty;
			ScrollDelta = pendingScroll;
			AnyDown = pendingAnyDown;

			pendingKeys.Clear();
			pendingText.Clear();
			pendingScroll = Vector2.zero;
			pendingAnyDown = false;

			UpdateMousePosition();
		}

		// Convert from window coordinates to pixel coordinates with origin at bottom left
		static void UpdateMousePosition()
		{
			float scaleX = Screen.width / (float)Screen.windowWidth;
			float scaleY = Screen.height / (float)Screen.windowHeight;

			if (MacHighDpi.TryGetMousePosition(out double x, out double y))
			{
				MousePosition = new Vector2((float)x * scaleX, (float)y * scaleY);
				return;
			}

			MouseState mouse = Mouse.GetState(); // origin at top left
			MousePosition = new Vector2(mouse.X * scaleX, Screen.height - mouse.Y * scaleY);
		}

		static KeyCode Map(Keys key)
		{
			if (key is >= Keys.A and <= Keys.Z) return KeyCode.A + (key - Keys.A);
			if (key is >= Keys.D0 and <= Keys.D9) return KeyCode.Alpha0 + (key - Keys.D0);

			return key switch
			{
				Keys.Back => KeyCode.Backspace,
				Keys.Tab => KeyCode.Tab,
				Keys.F7 => KeyCode.F7,
				Keys.F8 => KeyCode.F8,
				Keys.Enter => KeyCode.Return,
				Keys.Escape => KeyCode.Escape,
				Keys.Space => KeyCode.Space,
				Keys.Delete => KeyCode.Delete,
				Keys.OemPlus => KeyCode.Plus,
				Keys.OemMinus => KeyCode.Minus,
				Keys.Add => KeyCode.KeypadPlus,
				Keys.Subtract => KeyCode.KeypadMinus,
				Keys.Up => KeyCode.UpArrow,
				Keys.Down => KeyCode.DownArrow,
				Keys.Left => KeyCode.LeftArrow,
				Keys.Right => KeyCode.RightArrow,
				Keys.Home => KeyCode.Home,
				Keys.End => KeyCode.End,
				Keys.PageUp => KeyCode.PageUp,
				Keys.PageDown => KeyCode.PageDown,
				Keys.LeftShift => KeyCode.LeftShift,
				Keys.RightShift => KeyCode.RightShift,
				Keys.LeftControl => KeyCode.LeftControl,
				Keys.RightControl => KeyCode.RightControl,
				Keys.LeftAlt => KeyCode.LeftAlt,
				Keys.RightAlt => KeyCode.RightAlt,
				Keys.LeftWindows => KeyCode.LeftCommand,
				Keys.RightWindows => KeyCode.RightCommand,
				_ => KeyCode.None
			};
		}
	}
}
