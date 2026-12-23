using System;
using System.IO;
using Seb.Engine;

namespace DLS.SaveSystem
{
	public static class SavePaths
	{
		public const string ProjectFileName = "ProjectDescription.json";

		// The app settings are always stored here, since they contain the location of the save folder chosen by the user.
		public static readonly string DefaultDataPath = AppInfo.PersistentDataPath;
		public static readonly string AppSettingsPath = Path.Combine(DefaultDataPath, "AppSettings.json");

		// Path to the folder containing all project data. This is the default data path, unless the user has chosen a different save folder.
		public static string ProjectDataPath { get; private set; } = DefaultDataPath;

		// Path to save folder for all projects
		public static string ProjectsPath => Path.Combine(ProjectDataPath, "Projects");
		public static string DeletedProjectsPath => Path.Combine(ProjectDataPath, "Deleted Projects");

		public static void EnsureDirectoryExists(string directoryPath) => Directory.CreateDirectory(directoryPath);

		// Get the path at which project data is stored for the given save folder (null or empty for the default location).
		public static string GetProjectDataPath(string saveFolder)
		{
			if (string.IsNullOrEmpty(saveFolder)) return DefaultDataPath;

			// If the user has picked an existing data folder, then use it directly (instead of creating another one inside of it)
			string folderName = Path.GetFileName(Path.TrimEndingDirectorySeparator(saveFolder));
			return folderName == AppInfo.ProductName ? saveFolder : Path.Combine(saveFolder, AppInfo.ProductName);
		}

		// Start using the given save folder (null or empty for the default location).
		// If it doesn't exist or can't be written to, an exception is thrown and the current location remains in use.
		public static void SetSaveFolder(string saveFolder)
		{
			// Don't create a missing folder, since it might be on a drive that isn't currently connected
			if (!string.IsNullOrEmpty(saveFolder) && !Directory.Exists(saveFolder)) throw new DirectoryNotFoundException("Folder not found: " + saveFolder);

			string dataPath = GetProjectDataPath(saveFolder);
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
		public static string GetDeletedProjectPath(string projectName) => Path.Combine(DeletedProjectsPath, projectName);
		public static string GetChipsPath(string projectName) => Path.Combine(GetProjectPath(projectName), "Chips");
		public static string GetDeletedChipsPath(string projectName) => Path.Combine(GetProjectPath(projectName), "Deleted Chips");
		public static string GetProjectDescriptionPath(string projectName) => Path.Combine(GetProjectPath(projectName), ProjectFileName);
		public static string GetWorkStatesPath(string projectName) => Path.Combine(GetProjectPath(projectName), "Saved States");
		public static string GetOldWorkStatePath(string projectName) => Path.Combine(GetProjectPath(projectName), "WorkState.json"); // from when there was only one state per project
	}
}
