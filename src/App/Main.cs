using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Audio;
using DigitalLogicSimEvoMod.Interaction;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Graphics.UI;
using DigitalLogicSimEvoMod.Graphics.UI.Menus;
using DigitalLogicSimEvoMod.Graphics.World;
using DigitalLogicSimEvoMod.SaveSystem;
using DigitalLogicSimEvoMod.Seb.Helpers.Input;
using DigitalLogicSimEvoMod.Seb.Helpers.Input.Source;

namespace DigitalLogicSimEvoMod.App
{
	public static class Main
	{
		public static readonly Version DLSVersion = GetAppVersion(); // set in DigitalLogicSimEvoMod.csproj
		public static readonly Version DLSVersion_EarliestCompatible = new(2, 0, 0);
		public static readonly string LastUpdatedString = GetBuildDateString();
		public static AppSettings ActiveAppSettings;

		// The save folder from the settings, if it could not be used on startup (otherwise null)
		public static string UnavailableSaveFolder { get; private set; }

		public static Project ActiveProject { get; private set; }

		public static Vector2Int FullScreenResolution => DigitalLogicSimEvoModHost.DisplayResolution;
		public static AudioState audioState;

		public static void Init(AudioState audioState)
		{
			AppSettings settings = Loader.LoadAppSettings();
			InitSaveFolder(settings.SaveFolder);
			SaveAndApplyAppSettings(settings);
			Main.audioState = audioState;
		}

		public static void Update()
		{
			IInputSource inputSource = ExitConfirmationPopup.BlockInputIfOpen();

			if (UIDrawer.ActiveMenu != UIDrawer.MenuType.MainMenu)
			{
				CameraController.Update();
				ActiveProject.Update();

				InteractionState.ClearFrame();
				WorldDrawer.DrawWorld();
			}

			UIDrawer.Draw();

			HandleGlobalInput();

			InputHelper.InputSource = inputSource;
			ExitConfirmationPopup.DrawIfOpen();
		}


		// The window can be left as it is if the display settings haven't been changed (since the user may have resized it)
		public static void SaveAndApplyAppSettings(AppSettings newSettings, bool updateWindow = true)
		{
			newSettings.PanKeys = newSettings.PanKeys.ValidOrDefault();
			// Save new settings
			ActiveAppSettings = newSettings;
			Saver.SaveAppSettings(newSettings);
			// Apply settings to app
			DigitalLogicSimEvoModHost.SetVSync(newSettings.VSyncEnabled);
			if (!updateWindow) return;

			int width = newSettings.fullscreenMode is FullScreenMode.Windowed ? newSettings.ResolutionX : FullScreenResolution.x;
			int height = newSettings.fullscreenMode is FullScreenMode.Windowed ? newSettings.ResolutionY : FullScreenResolution.y;
			Screen.SetResolution(width, height, newSettings.fullscreenMode);
		}

		// Save without re-applying the display settings (since that would reset the size of the window)
		public static void SavePanKeyBindings(PanKeyBindings panKeys)
		{
			ActiveAppSettings.PanKeys = panKeys.ValidOrDefault();
			Saver.SaveAppSettings(ActiveAppSettings);
		}

		// Use the save folder from the settings, or the default location for now if it isn't available (for example if the drive isn't connected).
		static void InitSaveFolder(string saveFolder)
		{
			try
			{
				SavePaths.SetSaveFolder(saveFolder);
			}
			catch (Exception e)
			{
				Debug.LogError("Save folder is not available: " + e.Message);
				UnavailableSaveFolder = string.IsNullOrEmpty(saveFolder) ? SavePaths.ProjectsPath : saveFolder;
				UseDefaultSaveFolder();
			}
		}

		static void UseDefaultSaveFolder()
		{
			try
			{
				SavePaths.SetSaveFolder(null);
			}
			catch (Exception e)
			{
				Debug.LogError("Default save folder is not available: " + e.Message);
				SavePaths.UseFallbackLocation();
			}
		}

		// Change the folder in which projects are saved (null for the default location). Existing projects are not moved.
		// Saved immediately, without re-applying the display settings.
		public static bool TrySetSaveFolder(string saveFolder, out string error)
		{
			try
			{
				SavePaths.SetSaveFolder(saveFolder);
				ActiveAppSettings.SaveFolder = SavePaths.IsDefaultSaveFolder(saveFolder) ? null : saveFolder; // (so that the app folder can be moved)
				Saver.SaveAppSettings(ActiveAppSettings);
				UnavailableSaveFolder = null;
				error = string.Empty;
				return true;
			}
			catch (Exception e)
			{
				error = e is UnauthorizedAccessException ? "access denied" : e.Message; // (default message is too long to display, since it contains the path)
				return false;
			}
		}

		public static void LoadMainMenu()
		{
			UIDrawer.SetActiveMenu(UIDrawer.MenuType.MainMenu);
		}

		public static void LoadWorkState(WorkStateInfo workState) => CreateOrLoadProject(workState.ProjectName, string.Empty, workState.Path);

		// Optionally open a specific chip, or continue from a saved state of work
		public static void CreateOrLoadProject(string projectName, string startupChipName = "", string workStatePath = null)
		{
			if (Loader.ProjectExists(projectName)) ActiveProject = LoadProject(projectName);
			else ActiveProject = CreateProject(projectName);

			StatusMessageUI.Reset();

			bool restoredWorkState = workStatePath != null && ActiveProject.TryRestoreWorkState(workStatePath);
			if (!restoredWorkState) ActiveProject.LoadDevChipOrCreateNewIfDoesntExist(startupChipName);

			ActiveProject.StartSimulation();
			ActiveProject.audioState = audioState;
			UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
		}


		static Project CreateProject(string projectName)
		{
			ProjectDescription initialDescription = new()
			{
				ProjectName = projectName,
				DLSVersion_LastSaved = DLSVersion.ToString(),
				DLSVersion_EarliestCompatible = DLSVersion_EarliestCompatible.ToString(),
				CreationTime = DateTime.Now,
				Prefs_ChipPinNamesDisplayMode = PreferencesMenu.DisplayMode_OnHover,
				Prefs_MainPinNamesDisplayMode = PreferencesMenu.DisplayMode_OnHover,
				Prefs_StarredChipsLocation = PreferencesMenu.StarredChipsLocation_BottomBar,
				Prefs_SimTargetStepsPerSecond = 1000,
				Prefs_SimStepsPerClockTick = 250,
				Prefs_SimPaused = false,
				AllCustomChipNames = [],
				StarredList = BuiltinCollectionCreator.GetDefaultStarredList().ToList(),
				ChipCollections = new List<ChipCollection>(BuiltinCollectionCreator.CreateDefaultChipCollections())
			};

			Saver.SaveProjectDescription(initialDescription);
			return LoadProject(projectName);
		}

		public static void OpenSaveDataFolderInFileBrowser()
		{
			try
			{
				string path = SavePaths.ProjectDataPath;

				if (!Directory.Exists(path)) throw new DirectoryNotFoundException("Path does not exist: " + path);

				path = path.Replace("\\", "/");
				string url = "file://" + (path.StartsWith('/') ? path : "/" + path);
				AppInfo.OpenURL(url);
			}
			catch (Exception e)
			{
				Debug.LogError("Error opening folder: " + e.Message);
			}
		}

		static Version GetAppVersion()
		{
			var assemblyVersion = typeof(Main).Assembly.GetName().Version ?? throw new InvalidOperationException("App version is missing");
			return new Version(assemblyVersion.Major, assemblyVersion.Minor, assemblyVersion.Build);
		}

		static string GetBuildDateString()
		{
			var buildDate = typeof(Main).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(a => a.Key == "BuildDate").Value;
			return DateTime.ParseExact(buildDate ?? string.Empty, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
		}

		static Project LoadProject(string projectName) => Loader.LoadProject(projectName);

		static void HandleGlobalInput()
		{
			if (KeyboardShortcuts.OpenSaveDataFolderShortcutTriggered) OpenSaveDataFolderInFileBrowser();
		}

		public class Version
		{
			public readonly int Major;
			public readonly int Minor;
			public readonly int Patch;

			public Version(int major, int minor, int patch)
			{
				Major = major;
				Minor = minor;
				Patch = patch;
			}

			public int ToInt() => Major * 100000 + Minor * 1000 + Patch;

			public static Version Parse(string versionString)
			{
				string[] versionParts = versionString.Split('.');
				int major = int.Parse(versionParts[0], CultureInfo.InvariantCulture);
				int minor = int.Parse(versionParts[1], CultureInfo.InvariantCulture);
				int patch = int.Parse(versionParts[2], CultureInfo.InvariantCulture);
				return new Version(major, minor, patch);
			}

			public static bool TryParse(string versionString, out Version version)
			{
				try
				{
					version = Parse(versionString);
					return true;
				}
				catch
				{
					version = null;
					return false;
				}
			}

			public override string ToString() => $"{Major}.{Minor}.{Patch}";
		}
	}
}