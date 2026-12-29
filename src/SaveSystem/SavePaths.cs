using System;
using System.IO;
using System.Linq;
using DigitalLogicSimEvoMod.Engine;

namespace DigitalLogicSimEvoMod.SaveSystem
{
	public static class SavePaths
	{
		public const string ProjectFileName = "ProjectDescription.json";

		// The app settings are always stored here, since they contain the location of the save folder chosen by the user.
		// Projects used to be stored here by default as well.
		static readonly string userDataPath = AppInfo.PersistentDataPath;
		public static readonly string AppSettingsPath = Path.Combine(userDataPath, "AppSettings.json");

		// Where the settings and projects were stored before the app was renamed, latest first (empty if a data path was given on startup)
		static readonly string[] previousUserDataPaths = AppInfo.PreviousPersistentDataPaths;

		// Path to the latest settings from before the app was renamed (null if there are none)
		public static string PreviousAppSettingsPath => previousUserDataPaths.Select(path => Path.Combine(path, "AppSettings.json")).FirstOrDefault(File.Exists);

		// By default, projects are stored next to the app, in "projects/save" (unless a data path was given on startup, or the app is a macOS app bundle).
		static readonly string appFolderDataPath = Path.Combine(AppInfo.AppFolderPath, "projects");
		static readonly string defaultDataPath = string.IsNullOrEmpty(AppInfo.DataPathOverride) && !AppInfo.IsMacAppBundle ? appFolderDataPath : userDataPath;

		// Path to the folder containing all project data. This is the default data path, unless the user has chosen a different save folder.
		public static string ProjectDataPath { get; private set; } = defaultDataPath;

		// Path to save folder for all projects
		public static string ProjectsPath => GetProjectsPath(ProjectDataPath);
		public static string DeletedProjectsPath => Path.Combine(ProjectDataPath, "Deleted Projects");

		public static void EnsureDirectoryExists(string directoryPath) => Directory.CreateDirectory(directoryPath);

		// The previous default location of the projects, if the current default location is in use (otherwise null)
		public static string PreviousDefaultProjectsPath
		{
			get
			{
				if (ProjectDataPath == appFolderDataPath && ProjectCopier.ContainsProjects(GetProjectsPath(userDataPath))) return GetProjectsPath(userDataPath);
				if (ProjectDataPath != appFolderDataPath && ProjectDataPath != userDataPath) return null;
				return previousUserDataPaths.Select(GetProjectsPath).FirstOrDefault(ProjectCopier.ContainsProjects);
			}
		}

		static string GetProjectsPath(string dataPath) => Path.Combine(dataPath, dataPath == appFolderDataPath ? "save" : "Projects");

		// Get the path at which projects would be stored for the given save folder (null or empty for the default location).
		public static string GetProjectsPathForSaveFolder(string saveFolder) => GetProjectsPath(GetProjectDataPath(saveFolder));

		// True if the given folder is the default location, or the folder inside of it which contains the projects.
		public static bool IsDefaultSaveFolder(string saveFolder)
		{
			return string.IsNullOrEmpty(saveFolder) || IsSameFolder(saveFolder, defaultDataPath) || IsSameFolder(saveFolder, GetProjectsPath(defaultDataPath));
		}

		static bool IsSameFolder(string pathA, string pathB)
		{
			StringComparison comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
			return string.Equals(Normalize(pathA), Normalize(pathB), comparison);

			static string Normalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
		}

		// Get the path at which project data is stored for the given save folder (null or empty for the default location).
		static string GetProjectDataPath(string saveFolder)
		{
			if (IsDefaultSaveFolder(saveFolder)) return defaultDataPath;

			// If the user has picked an existing data folder, then use it directly (instead of creating another one inside of it)
			string folderName = Path.GetFileName(Path.TrimEndingDirectorySeparator(saveFolder));
			if (folderName == AppInfo.ProductName) return saveFolder;
			if (AppInfo.PreviousProductNames.Contains(folderName) && ContainsProjects(saveFolder)) return saveFolder;

			// Keep using the data folder from before the app was renamed, unless there's a new one
			string dataPath = Path.Combine(saveFolder, AppInfo.ProductName);
			if (Directory.Exists(dataPath)) return dataPath;
			return AppInfo.PreviousProductNames.Select(name => Path.Combine(saveFolder, name)).FirstOrDefault(ContainsProjects) ?? dataPath;

			static bool ContainsProjects(string path) => ProjectCopier.ContainsProjects(GetProjectsPath(path));
		}

		// Start using the given save folder (null or empty for the default location).
		// If it doesn't exist or can't be written to, an exception is thrown and the current location remains in use.
		public static void SetSaveFolder(string saveFolder)
		{
			// Don't create a missing folder, since it might be on a drive that isn't currently connected
			if (!string.IsNullOrEmpty(saveFolder) && !Directory.Exists(saveFolder)) throw new DirectoryNotFoundException("Folder not found: " + saveFolder);

			SetProjectDataPath(GetProjectDataPath(saveFolder));
		}

		// For when the default location can't be used (for example if the app is in a folder that requires administrator rights).
		public static void UseFallbackLocation() => SetProjectDataPath(userDataPath);

		static void SetProjectDataPath(string dataPath)
		{
			EnsureDirectoryExists(dataPath);
			EnsureCanWriteTo(dataPath);

			ProjectDataPath = dataPath;
			EnsureDirectoryExists(ProjectsPath);
		}

		static void EnsureCanWriteTo(string directoryPath)
		{
			string testFilePath = Path.Combine(directoryPath, $"write-test-{Guid.NewGuid():N}.tmp");
			using FileStream testFile = new(testFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
			testFile.WriteByte(0);
		}

		// ---- Path to save folder for a specific project ----
		public static string GetProjectPath(string projectName) => Path.Combine(ProjectsPath, projectName);
		public static string GetChipsPath(string projectName) => Path.Combine(GetProjectPath(projectName), "Chips");
		public static string GetDeletedChipsPath(string projectName) => Path.Combine(GetProjectPath(projectName), "Deleted Chips");
		public static string GetProjectDescriptionPath(string projectName) => Path.Combine(GetProjectPath(projectName), ProjectFileName);
		public static string GetWorkStatesPath(string projectName) => Path.Combine(GetProjectPath(projectName), "Saved States");
		public static string GetOldWorkStatePath(string projectName) => Path.Combine(GetProjectPath(projectName), "WorkState.json"); // from when there was only one state per project
	}
}
