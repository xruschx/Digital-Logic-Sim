using System;
using System.Diagnostics;
using System.IO;

namespace DigitalLogicSimEvoMod.Engine
{
	public static class AppInfo
	{
		const string CompanyName = "SebastianLague";
		public const string ProductName = "DigitalLogicSimEvoMod";

		// Names used before the app was renamed (latest first). Must not be changed, since folders with these names contain existing save data.
		public static readonly string[] PreviousProductNames = ["Digital-Logic-Sim-Evo-Mod", "Digital-Logic-Sim"];

#if DEBUG
		public static bool IsDebugBuild => true;
#else
		public static bool IsDebugBuild => false;
#endif

		// If set, save data is read from/written to this path instead of the default one. Must be assigned at startup.
		public static string DataPathOverride;

		public static event Action QuitRequested;

		// Folder containing the app itself
		public static string AppFolderPath => AppContext.BaseDirectory;

		// True if running from a macOS app bundle (DigitalLogicSimEvoMod.app/Contents/MacOS). Nothing should be written to the app folder in that case:
		// it may be read-only, is replaced when updating the app, and modifying it invalidates the app's signature.
		public static bool IsMacAppBundle => OperatingSystem.IsMacOS() && Path.TrimEndingDirectorySeparator(AppFolderPath).EndsWith(".app/Contents/MacOS", StringComparison.OrdinalIgnoreCase);

		public static string PersistentDataPath => string.IsNullOrEmpty(DataPathOverride) ? GetPersistentDataPath(ProductName) : Path.GetFullPath(DataPathOverride);

		// Locations used before the app was renamed, latest first (the oldest is also that of the original Unity version). Empty if a different path was given on startup.
		public static string[] PreviousPersistentDataPaths => string.IsNullOrEmpty(DataPathOverride) ? Array.ConvertAll(PreviousProductNames, GetPersistentDataPath) : [];

		static string GetPersistentDataPath(string productName)
		{
			string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
			string root;

			if (OperatingSystem.IsWindows()) root = Path.Combine(home, "AppData", "LocalLow");
			else if (OperatingSystem.IsMacOS()) root = Path.Combine(home, "Library", "Application Support");
			else
			{
				string config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
				root = Path.Combine(string.IsNullOrEmpty(config) ? Path.Combine(home, ".config") : config, "unity3d");
			}

			return Path.Combine(root, CompanyName, productName);
		}

		public static void Quit() => QuitRequested?.Invoke();

		public static void OpenURL(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
	}
}
