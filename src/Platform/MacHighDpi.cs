using System;
using System.Runtime.InteropServices;

namespace DigitalLogicSimEvoMod.Platform
{
	// MonoGame creates its window without support for high-dpi rendering, meaning that on retina displays everything would be
	// rendered at half resolution and then stretched. This enables full resolution rendering for the window's OpenGL surface.
	static unsafe partial class MacHighDpi
	{
		const string ObjC = "/usr/lib/libobjc.A.dylib";

		static IntPtr nsWindow;

		[StructLayout(LayoutKind.Sequential)]
		struct NSPoint
		{
			public double x, y;
		}

		[LibraryImport(ObjC, StringMarshalling = StringMarshalling.Utf8)] private static partial IntPtr sel_registerName(string name);
		[LibraryImport(ObjC, StringMarshalling = StringMarshalling.Utf8)] private static partial IntPtr objc_getClass(string name);
		[LibraryImport(ObjC, EntryPoint = "objc_msgSend")] private static partial IntPtr Send(IntPtr obj, IntPtr selector);
		[LibraryImport(ObjC, EntryPoint = "objc_msgSend")] private static partial void SendByte(IntPtr obj, IntPtr selector, byte value);
		[LibraryImport(ObjC, EntryPoint = "objc_msgSend")] private static partial double SendGetDouble(IntPtr obj, IntPtr selector);
		[LibraryImport(ObjC, EntryPoint = "objc_msgSend")] private static partial NSPoint SendGetPoint(IntPtr obj, IntPtr selector);

		public static void Enable(IntPtr sdlWindow)
		{
			if (!OperatingSystem.IsMacOS()) return;

			Sdl.SysWMInfo info = default;
			Sdl.SDL_GetVersion(&info);
			if (Sdl.SDL_GetWindowWMInfo(sdlWindow, &info) == 0 || info.window == IntPtr.Zero) return;

			nsWindow = info.window;
			IntPtr view = Send(nsWindow, sel_registerName("contentView"));
			SendByte(view, sel_registerName("setWantsBestResolutionOpenGLSurface:"), 1);
			UpdateContext();
		}

		// Let OpenGL know that the size of the surface has changed
		public static void UpdateContext()
		{
			if (nsWindow == IntPtr.Zero) return;
			IntPtr context = Send(objc_getClass("NSOpenGLContext"), sel_registerName("currentContext"));
			if (context != IntPtr.Zero) Send(context, sel_registerName("update"));
		}

		// Number of pixels per desktop unit
		public static double GetScale()
		{
			if (nsWindow == IntPtr.Zero) return 1;
			double scale = SendGetDouble(nsWindow, sel_registerName("backingScaleFactor"));
			return scale > 0 ? scale : 1;
		}

		// Get mouse position in desktop units, relative to the bottom left corner of the window's content.
		// On displays with a notch, macOS places fullscreen windows below the notch, but SDL still reports them as being at the top
		// of the display. The position that MonoGame calculates from that is too low, so the window has to be asked directly instead.
		public static bool TryGetMousePosition(out double x, out double y)
		{
			x = y = 0;
			if (nsWindow == IntPtr.Zero) return false;

			NSPoint point = SendGetPoint(nsWindow, sel_registerName("mouseLocationOutsideOfEventStream"));
			x = point.x;
			y = point.y;
			return true;
		}
	}
}
