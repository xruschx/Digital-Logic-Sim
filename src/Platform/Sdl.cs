using System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace DigitalLogicSimEvoMod.Platform
{
	// The few SDL functions which are needed, but not exposed by MonoGame.
	// These are called on the same copy of the SDL library that MonoGame itself ships with and uses.
	static unsafe partial class Sdl
	{
		const string Lib = "SDL2";

		public const uint EventMouseButtonDown = 0x401;
		public const uint EventMouseButtonUp = 0x402;
		public const uint EventMouseWheel = 0x403;

		const uint WindowMinimizedFlag = 0x40;
		const uint WindowMaximizedFlag = 0x80;

		[StructLayout(LayoutKind.Explicit, Size = 56)]
		public struct Event
		{
			[FieldOffset(0)] public uint type;
			[FieldOffset(16)] public byte button; // 1 = left, 2 = middle, 3 = right
			[FieldOffset(24)] public uint wheelDirection; // 1 = flipped
			[FieldOffset(28)] public float wheelPreciseX;
			[FieldOffset(32)] public float wheelPreciseY;
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct Rect
		{
			public int x, y, w, h;
		}

		// 3 version bytes, subsystem, and then a union (of which the first member is a pointer to the window)
		[StructLayout(LayoutKind.Explicit, Size = 128)]
		public struct SysWMInfo
		{
			[FieldOffset(0)] public byte major;
			[FieldOffset(1)] public byte minor;
			[FieldOffset(2)] public byte patch;
			[FieldOffset(8)] public IntPtr window;
		}

		[LibraryImport(Lib)] public static partial void SDL_AddEventWatch(delegate* unmanaged[Cdecl]<IntPtr, Event*, int> filter, IntPtr userData);
		[LibraryImport(Lib)] private static partial IntPtr SDL_GetClipboardText();
		[LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] private static partial int SDL_SetClipboardText(string text);
		[LibraryImport(Lib)] private static partial void SDL_free(IntPtr ptr);
		[LibraryImport(Lib)] public static partial void SDL_GetWindowSize(IntPtr window, out int width, out int height);
		[LibraryImport(Lib)] public static partial int SDL_GetWindowDisplayIndex(IntPtr window);
		[LibraryImport(Lib)] public static partial int SDL_GetDisplayUsableBounds(int displayIndex, out Rect rect);
		[LibraryImport(Lib)] private static partial uint SDL_GetWindowFlags(IntPtr window);
		[LibraryImport(Lib)] public static partial int SDL_GL_SetSwapInterval(int interval);
		[LibraryImport(Lib)] public static partial void SDL_MaximizeWindow(IntPtr window);
		[LibraryImport(Lib)] public static partial void SDL_RestoreWindow(IntPtr window);
		[LibraryImport(Lib)] public static partial void SDL_GetVersion(SysWMInfo* version);
		[LibraryImport(Lib)] public static partial int SDL_GetWindowWMInfo(IntPtr window, SysWMInfo* info);

		public static string GetClipboardText()
		{
			IntPtr ptr = SDL_GetClipboardText();
			if (ptr == IntPtr.Zero) return string.Empty;

			string text = Marshal.PtrToStringUTF8(ptr) ?? string.Empty;
			SDL_free(ptr);
			return text;
		}

		public static bool IsWindowMaximized(IntPtr window) => (SDL_GetWindowFlags(window) & WindowMaximizedFlag) != 0;

		public static void ShowWindowIfMinimized(IntPtr window)
		{
			if ((SDL_GetWindowFlags(window) & WindowMinimizedFlag) != 0) SDL_RestoreWindow(window);
		}

		public static void SetClipboardText(string text) => _ = SDL_SetClipboardText(text ?? string.Empty);

		// Must be called before any of the functions above
		public static void Init()
		{
			NativeLibrary.SetDllImportResolver(typeof(Sdl).Assembly, Resolve);
		}

		static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? searchPath)
		{
			if (name != Lib) return IntPtr.Zero;

			string[] candidates = OperatingSystem.IsWindows() ? ["SDL2.dll"]
				: OperatingSystem.IsMacOS() ? ["libSDL2.dylib", "libSDL2-2.0.0.dylib"]
				: ["libSDL2-2.0.so.0", "libSDL2-2.0.so", "libSDL2.so"];

			foreach (string candidate in candidates)
			{
				if (NativeLibrary.TryLoad(candidate, assembly, searchPath, out IntPtr handle)) return handle;
			}

			return IntPtr.Zero;
		}
	}
}
