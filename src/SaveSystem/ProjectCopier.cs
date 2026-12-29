using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DigitalLogicSimEvoMod.Engine;

namespace DigitalLogicSimEvoMod.SaveSystem
{
	// Copies projects from one save folder to another in the background. The originals are kept, and existing projects are never overwritten.
	public class ProjectCopier
	{
		readonly string sourceProjectsPath;
		readonly string targetDataPath;
		readonly string targetProjectsPath;
		readonly List<string> failedProjects = [];
		Task task;
		int numProcessed;

		public readonly string[] ProjectNames; // projects which can be copied
		public readonly int NumAlreadyExisting; // projects which are skipped, because the target has a project with the same name

		public int NumProcessed => Volatile.Read(ref numProcessed);
		public bool IsFinished => task is { IsCompleted: true };
		public IReadOnlyList<string> FailedProjects => failedProjects; // only valid once finished

		public ProjectCopier(string sourceProjectsPath, string targetDataPath, string targetProjectsPath)
		{
			this.sourceProjectsPath = sourceProjectsPath;
			this.targetDataPath = targetDataPath;
			this.targetProjectsPath = targetProjectsPath;

			string[] allNames = FindProjectNames(sourceProjectsPath);
			ProjectNames = allNames.Where(name => !Path.Exists(Path.Combine(targetProjectsPath, name))).ToArray();
			NumAlreadyExisting = allNames.Length - ProjectNames.Length;
		}

		public void Start() => task = Task.Run(CopyAll);

		void CopyAll()
		{
			foreach (string projectName in ProjectNames)
			{
				// Copy to a temporary folder first, so that a failure can't result in an incomplete project
				string tempPath = Path.Combine(targetDataPath, $"copy-{Guid.NewGuid():N}.tmp");

				try
				{
					string sourcePath = Path.Combine(sourceProjectsPath, projectName);
					if (IsInsideFolder(targetDataPath, sourcePath)) throw new IOException("Can't copy project into itself");

					SaveUtils.CopyDirectory(sourcePath, tempPath, true);
					Directory.Move(tempPath, Path.Combine(targetProjectsPath, projectName));
				}
				catch (Exception e)
				{
					Debug.LogError($"Failed to copy project {projectName}: {e.Message}");
					failedProjects.Add(projectName);
					TryDelete(tempPath);
				}

				Interlocked.Increment(ref numProcessed);
			}
		}

		public static bool ContainsProjects(string projectsPath) => FindProjectNames(projectsPath).Length > 0;

		static string[] FindProjectNames(string projectsPath)
		{
			try
			{
				return Directory.EnumerateDirectories(projectsPath)
					.Where(path => File.Exists(Path.Combine(path, SavePaths.ProjectFileName)))
					.Select(Path.GetFileName)
					.ToArray();
			}
			catch (Exception)
			{
				return []; // Folder doesn't exist, or can't be accessed
			}
		}

		static bool IsInsideFolder(string path, string folder)
		{
			string relativePath = Path.GetRelativePath(folder, path);
			return !Path.IsPathRooted(relativePath) && relativePath != ".." && !relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
		}

		static void TryDelete(string path)
		{
			try
			{
				if (Directory.Exists(path)) Directory.Delete(path, true);
			}
			catch (Exception e)
			{
				Debug.LogError("Failed to delete temporary folder: " + e.Message);
			}
		}
	}
}
