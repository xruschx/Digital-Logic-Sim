using System;
using System.Runtime.InteropServices;

namespace DLS.Platform
{
	// MonoGame creates its window without support for high-dpi rendering, meaning that on retina displays everything would be
	// rendered at half resolution and then stretched. This enables full resolution rendering for the window's OpenGL surface.
	static unsafe partial class MacHighDpi
	{
		const string ObjC = "/usr/lib/libobjc.A.dylib";

		static IntPtr nsWindow;

		[LibraryImport(ObjC, StringMarshalling = StringMarshalling.Utf8)] private static partial IntPtr sel_registerName(string name);
		[LibraryImport(ObjC, StringMarshalling = StringMarshalling.Utf8)] private static partial IntPtr objc_getClass(string name);
		[LibraryImport(ObjC, EntryPoint = "objc_msgSend")] private static partial IntPtr Send(IntPtr obj, IntPtr selector);
		[LibraryImport(ObjC, EntryPoint = "objc_msgSend")] private static partial void SendByte(IntPtr obj, IntPtr selector, byte value);
		[LibraryImport(ObjC, EntryPoint = "objc_msgSend")] private static partial double SendGetDouble(IntPtr obj, IntPtr selector);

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
	}
}
