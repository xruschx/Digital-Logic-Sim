using System;
using DigitalLogicSimEvoMod.Engine;

namespace DigitalLogicSimEvoMod.Description.Types
{
	public struct AppSettings
	{
		// Increase when saved settings from older versions need to be updated (see UpgradeFromOlderVersion)
		const int CurrentVersion = 1;

		public int Version; // 0 if saved before versioning was introduced
		public int ResolutionX;
		public int ResolutionY;
		public FullScreenMode fullscreenMode;
		public bool VSyncEnabled;
		public PanKeyBindings PanKeys; // default keys are used if not set
		public string SaveFolder; // folder chosen by the user for saving projects in (default location is used if not set)

		public static AppSettings Default() =>
			new()
			{
				Version = CurrentVersion,
				ResolutionX = 1920,
				ResolutionY = 1080,
				fullscreenMode = FullScreenMode.MaximizedWindow,
				VSyncEnabled = true
			};

		public static AppSettings UpgradeFromOlderVersion(AppSettings settings)
		{
			// Borderless fullscreen used to be the default, and was saved on first launch. Switch to the new default once,
			// after which the mode is only changed by the user.
			if (settings is { Version: < 1, fullscreenMode: FullScreenMode.FullScreenWindow })
			{
				settings.fullscreenMode = FullScreenMode.MaximizedWindow;
			}

			settings.Version = Math.Max(settings.Version, CurrentVersion);
			return settings;
		}
	}
}
