using System;
using System.Runtime.InteropServices;

namespace DigitalLogicSimEvoMod.Platform
{
	// SDL automatically creates a menu bar for the app on macOS, with a 'Quit' item that is triggered by cmd+Q and closes the app immediately.
	// The shortcut is removed from that item so that Digital Logic Sim Evo Mod can handle it instead (and warn the player about unsaved changes).
	static partial class MacMenu
	{
		const string ObjC = "/usr/lib/libobjc.A.dylib";

		[LibraryImport(ObjC, StringMarshalling = StringMarshalling.Utf8)] private static partial IntPtr sel_registerName(string name);
		[LibraryImport(ObjC, StringMarshalling = StringMarshalling.Utf8)] private static partial IntPtr objc_getClass(string name);
		[LibraryImport(ObjC, EntryPoint = "objc_msgSend")] private static partial IntPtr Send(IntPtr obj, IntPtr selector);
		[LibraryImport(ObjC, EntryPoint = "objc_msgSend")] private static partial IntPtr SendIndex(IntPtr obj, IntPtr selector, nint index);
		[LibraryImport(ObjC, EntryPoint = "objc_msgSend")] private static partial void SendObject(IntPtr obj, IntPtr selector, IntPtr value);

		public static void RemoveQuitShortcut()
		{
			if (!OperatingSystem.IsMacOS()) return;

			IntPtr app = Send(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
			IntPtr appMenuItem = GetItem(Send(app, sel_registerName("mainMenu")), 0);
			IntPtr appMenu = Send(appMenuItem, sel_registerName("submenu"));
			IntPtr quitAction = sel_registerName("terminate:");

			for (nint i = 0; i < GetItemCount(appMenu); i++)
			{
				IntPtr item = GetItem(appMenu, i);
				if (Send(item, sel_registerName("action")) != quitAction) continue;

				IntPtr emptyString = Send(objc_getClass("NSString"), sel_registerName("string"));
				SendObject(item, sel_registerName("setKeyEquivalent:"), emptyString);
			}
		}

		// Note: sending messages to null is allowed in Objective-C, and returns zero
		static nint GetItemCount(IntPtr menu) => Send(menu, sel_registerName("numberOfItems"));

		static IntPtr GetItem(IntPtr menu, nint index) => index < GetItemCount(menu) ? SendIndex(menu, sel_registerName("itemAtIndex:"), index) : IntPtr.Zero;
	}
}
