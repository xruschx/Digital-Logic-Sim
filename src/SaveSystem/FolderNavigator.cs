using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DigitalLogicSimEvoMod.SaveSystem
{
	// Allows for stepping through the folders on the computer (used by the folder selection menu)
	public class FolderNavigator
	{
		// Hidden folders are skipped (on Mac and Linux this includes all names starting with a dot).
		// An inaccessible folder should result in an error, rather than looking like it is empty.
		static readonly EnumerationOptions enumerationOptions = new()
		{
			IgnoreInaccessible = false,
			AttributesToSkip = FileAttributes.Hidden | FileAttributes.System
		};

		public string CurrentPath { get; private set; } = string.Empty;
		public string ParentPath { get; private set; } // null if current folder is the root
		public string[] FolderNames { get; private set; } = [];
		public (string name, string path)[] Shortcuts { get; private set; } = [];
		public string ErrorMessage { get; private set; } = string.Empty;

		// Begin at the given folder, or at the closest parent folder that can be opened
		public void Start(string path)
		{
			Shortcuts = FindShortcuts();

			for (string p = path; !string.IsNullOrEmpty(p); p = Path.GetDirectoryName(p))
			{
				if (TryOpen(p)) return;
			}

			foreach ((_, string shortcutPath) in Shortcuts)
			{
				if (TryOpen(shortcutPath)) return;
			}
		}

		public string GetSubfolderPath(string folderName) => Path.Combine(CurrentPath, folderName);

		// Go to the given folder. If it can't be opened, the current folder remains open and the error message is set.
		public bool TryOpen(string path)
		{
			try
			{
				DirectoryInfo directory = new(path);
				FolderNames = directory.EnumerateDirectories("*", enumerationOptions).Select(d => d.Name).Order(StringComparer.CurrentCultureIgnoreCase).ToArray();
				CurrentPath = directory.FullName;
				ParentPath = directory.Parent?.FullName;
				ErrorMessage = string.Empty;
				return true;
			}
			catch (Exception e)
			{
				ErrorMessage = e is UnauthorizedAccessException ? "Access denied: " + path : "Can't open folder: " + path;
				return false;
			}
		}

		public void SetErrorMessage(string message) => ErrorMessage = message;

		static (string name, string path)[] FindShortcuts()
		{
			List<(string name, string path)> shortcuts = [];

			AddIfExists("Home", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
			AddIfExists("Desktop", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
			AddIfExists("Documents", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));

			if (OperatingSystem.IsWindows())
			{
				// Note: only the names are used here, since testing if a drive is ready may take a long time for disconnected network drives
				foreach (DriveInfo drive in DriveInfo.GetDrives())
				{
					shortcuts.Add((Path.TrimEndingDirectorySeparator(drive.Name).TrimEnd('\\'), drive.Name));
				}
			}
			else
			{
				AddIfExists("/", "/");

				// Folders inside of which external drives are mounted
				string[] mountFolders = OperatingSystem.IsMacOS()
					? ["/Volumes"]
					: [Path.Combine("/media", Environment.UserName), Path.Combine("/run/media", Environment.UserName), "/mnt"];

				foreach (string mountFolder in mountFolders)
				{
					AddSubfolders(mountFolder);
				}
			}

			return shortcuts.ToArray();

			void AddIfExists(string name, string path)
			{
				if (Directory.Exists(path) && shortcuts.TrueForAll(s => s.path != path)) shortcuts.Add((name, path));
			}

			void AddSubfolders(string path)
			{
				try
				{
					foreach (string subfolder in Directory.EnumerateDirectories(path, "*", enumerationOptions))
					{
						AddIfExists(Path.GetFileName(subfolder), subfolder);
					}
				}
				catch (Exception)
				{
					// Folder doesn't exist on this system (or isn't accessible), so there's nothing to add
				}
			}
		}
	}
}
