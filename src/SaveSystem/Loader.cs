using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DigitalLogicSimEvoMod.Description;
using DigitalLogicSimEvoMod.Description.Serialization;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Graphics;
using DigitalLogicSimEvoMod.Graphics.UI.Menus;

namespace DigitalLogicSimEvoMod.SaveSystem
{
	public static class Loader
	{
		public static AppSettings LoadAppSettings()
		{
			// Use the settings from before the app was renamed until new ones have been saved
			string settingsPath = File.Exists(SavePaths.AppSettingsPath) ? SavePaths.AppSettingsPath : SavePaths.PreviousAppSettingsPath;

			if (File.Exists(settingsPath))
			{
				string settingsString = File.ReadAllText(settingsPath);
				return AppSettings.UpgradeFromOlderVersion(Serializer.DeserializeAppSettings(settingsString));
			}

			return AppSettings.Default();
		}

		public static Project LoadProject(string projectName)
		{
			ProjectDescription projectDescription = LoadProjectDescription(projectName);
			ChipLibrary chipLibrary = LoadChipLibrary(projectDescription);
			BuiltinCollectionCreator.AddMissingChips(projectDescription.ChipCollections, chipLibrary);
			return new Project(projectDescription, chipLibrary);
		}

		public static bool ProjectExists(string projectName)
		{
			string path = SavePaths.GetProjectDescriptionPath(projectName);
			return File.Exists(path);
		}

		public static ProjectDescription LoadProjectDescription(string projectName)
		{
			string path = SavePaths.GetProjectDescriptionPath(projectName);
			if (!File.Exists(path)) throw new FileNotFoundException("No project description found at " + path);

			ProjectDescription desc = Serializer.DeserializeProjectDescription(File.ReadAllText(path));
			desc.ProjectName = projectName; // Enforce name = directory name (in case player modifies manually -- operations like deleting projects rely on this)

			for (int i = 0; i < desc.StarredList.Count; i++)
			{
				StarredItem starred = desc.StarredList[i];
				starred.CacheDisplayStrings();
				desc.StarredList[i] = starred;
			}

			foreach (ChipCollection collection in desc.ChipCollections)
			{
				collection.UpdateDisplayStrings();
			}

			return desc;
		}

		public static WorkState LoadWorkState(string path)
		{
			WorkState state = Serializer.DeserializeWorkState(File.ReadAllText(path)) ?? throw new InvalidDataException("Saved state is empty");
			if (state.SaveTime == default) state.SaveTime = File.GetLastWriteTime(path);
			return state;
		}

		// Get paths of all the states of work that have been saved in the given project
		public static string[] GetWorkStatePaths(string projectName)
		{
			string directoryPath = SavePaths.GetWorkStatesPath(projectName);
			string oldPath = SavePaths.GetOldWorkStatePath(projectName);

			string[] paths = Directory.Exists(directoryPath) ? Directory.GetFiles(directoryPath, "*.json") : [];
			return File.Exists(oldPath) ? [.. paths, oldPath] : paths;
		}

		// Get list of the saved states of work from all projects (most recent first)
		public static WorkStateInfo[] LoadAllWorkStateInfos()
		{
			List<WorkStateInfo> infos = [];

			foreach (ProjectDescription project in LoadAllProjectDescriptions())
			{
				(bool canOpenProject, string failureReason) = MainMenu.CanOpenProject(project);

				foreach (string path in GetWorkStatePaths(project.ProjectName))
				{
					WorkStateInfo info = LoadWorkStateInfo(path, project.ProjectName);
					if (!canOpenProject) info.Problem = failureReason;
					infos.Add(info);
				}
			}

			return infos.OrderByDescending(i => i.SaveTime).ToArray();
		}

		static WorkStateInfo LoadWorkStateInfo(string path, string projectName)
		{
			WorkStateInfo info = new() { Path = path, ProjectName = projectName };

			try
			{
				if (!Serializer.TryReadWorkStateInfo(path, out info.SaveTime, out info.ChipName))
				{
					// Saved by a version that didn't store this info at the start of the file
					WorkState state = LoadWorkState(path);
					info.SaveTime = state.SaveTime;
					info.ChipName = state.ChipName;
				}
			}
			catch (Exception e)
			{
				Debug.LogError("Failed to read saved state: " + e.Message);
				info.SaveTime = File.GetLastWriteTime(path);
				info.ChipName = "(unreadable)";
				info.Problem = "This saved state is damaged and can't be loaded.";
			}

			return info;
		}

		// Get list of saved project descriptions (ordered by last save time)
		public static ProjectDescription[] LoadAllProjectDescriptions()
		{
			List<ProjectDescription> projectDescriptions = [];

			// Save folder might be on a drive that has been disconnected
			if (!Directory.Exists(SavePaths.ProjectsPath)) return [];

			foreach (string dir in Directory.EnumerateDirectories(SavePaths.ProjectsPath))
			{
				try
				{
					string projectName = Path.GetFileName(dir);
					projectDescriptions.Add(LoadProjectDescription(projectName));
				}
				catch (Exception)
				{
					// Ignore invalid project directory
				}
			}

			projectDescriptions.Sort((a, b) => b.LastSaveTime.CompareTo(a.LastSaveTime));
			return projectDescriptions.ToArray();
		}

		static ChipLibrary LoadChipLibrary(ProjectDescription projectDescription)
		{
			string chipDirectoryPath = SavePaths.GetChipsPath(projectDescription.ProjectName);
			ChipDescription[] loadedChips = new ChipDescription[projectDescription.AllCustomChipNames.Length];

			if (!Directory.Exists(chipDirectoryPath) && loadedChips.Length > 0) throw new DirectoryNotFoundException(chipDirectoryPath);

			ChipDescription[] builtinChips = BuiltinChipCreator.CreateAllBuiltinChipDescriptions();
			HashSet<string> customChipNameHashset = new(ChipDescription.NameComparer);

			for (int i = 0; i < loadedChips.Length; i++)
			{
				string chipPath = Path.Combine(chipDirectoryPath, projectDescription.AllCustomChipNames[i] + ".json");
				string chipSaveString = File.ReadAllText(chipPath);

				ChipDescription chipDesc = Serializer.DeserializeChipDescription(chipSaveString);
				loadedChips[i] = chipDesc;
				customChipNameHashset.Add(chipDesc.Name);
			}


			// If built-in chip name conflicts with a custom chip, the built-in chip must have been added in a newer version.
			// In that case, simply exclude the built-in chip. TODO: warn player that they should rename their chip if they want access to new builtin version
			builtinChips = builtinChips.Where(b => !customChipNameHashset.Contains(b.Name)).ToArray();

			UpgradeHelper.ApplyVersionChanges(loadedChips);
			return new ChipLibrary(loadedChips, builtinChips);
		}
	}
}