using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DLS.Description;
using DLS.DigitalLogicSim;
using Seb.Engine;

namespace DLS.SaveSystem
{
	public static class Loader
	{
		public static AppSettings LoadAppSettings()
		{
			if (File.Exists(SavePaths.AppSettingsPath))
			{
				string settingsString = File.ReadAllText(SavePaths.AppSettingsPath);
				return AppSettings.UpgradeFromOlderVersion(Serializer.DeserializeAppSettings(settingsString));
			}

			return AppSettings.Default();
		}

		public static Project LoadProject(string projectName)
		{
			ProjectDescription projectDescription = LoadProjectDescription(projectName);
			ChipLibrary chipLibrary = LoadChipLibrary(projectDescription);
			BuiltinCollectionCreator.AddMissingIntegratedCircuits(projectDescription.ChipCollections, chipLibrary);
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

		// Load the saved state of work (null if none has been saved)
		public static WorkState LoadWorkState(string projectName)
		{
			string path = SavePaths.GetWorkStatePath(projectName);
			if (!File.Exists(path)) return null;

			return Serializer.DeserializeWorkState(File.ReadAllText(path)) ?? throw new InvalidDataException("Saved state is empty");
		}

		// Load the saved state of work (null if none has been saved, or if it's invalid)
		public static WorkState TryLoadWorkState(string projectName)
		{
			try
			{
				return LoadWorkState(projectName);
			}
			catch (Exception e)
			{
				Debug.LogError("Failed to load saved state: " + e.Message);
				return null;
			}
		}

		// Get name of the project in which the state of work was saved most recently (null if there is none)
		public static string FindProjectWithLatestWorkState()
		{
			return Directory.EnumerateDirectories(SavePaths.ProjectsPath)
				.Select(Path.GetFileName)
				.Where(name => ProjectExists(name) && File.Exists(SavePaths.GetWorkStatePath(name)))
				.MaxBy(name => File.GetLastWriteTimeUtc(SavePaths.GetWorkStatePath(name)));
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