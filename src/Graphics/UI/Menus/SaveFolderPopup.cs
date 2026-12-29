using System;
using DigitalLogicSimEvoMod.Interaction;
using DigitalLogicSimEvoMod.App;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.SaveSystem;
using DigitalLogicSimEvoMod.Seb.Helpers;
using DigitalLogicSimEvoMod.Seb.SebVis;
using DigitalLogicSimEvoMod.Seb.SebVis.UI;
using DigitalLogicSimEvoMod.Seb.Types;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	// Lets the user browse the folders on their computer, and pick one in which projects will be saved
	public static class SaveFolderPopup
	{
		const float Width = 76;
		const float ShortcutsWidth = 18;
		const float ListHeight = 25;
		const float RowHeight = 2;
		const float RowSpacing = 0.25f;
		const float TextPad = 1;
		const float CopyPanelWidth = 62;

		static readonly UIHandle ID_ShortcutsScrollView = new("SaveFolderPopup_Shortcuts");
		static readonly UIHandle ID_FoldersScrollView = new("SaveFolderPopup_Folders");
		static readonly string[] buttonNames = ["CANCEL", "USE DEFAULT", "SELECT"];
		static readonly string[] copyOfferButtonNames = ["DON'T COPY", "COPY"];
		static readonly string[] copyFinishedButtonNames = ["OK"];

		static readonly Seb.SebVis.UI.UI.ScrollViewDrawElementFunc drawShortcut = DrawShortcut;
		static readonly Seb.SebVis.UI.UI.ScrollViewDrawContentFunc drawFolders = DrawFolders;
		static readonly FolderNavigator navigator = new();

		static Bounds2D foldersBounds;
		static string pathToOpen; // folder which was clicked on this frame
		static bool ignoreInputs; // true while dragging scrollbar, and on the frame in which the popup is opened

		static bool openedThisFrame;

		// Offers to copy the existing projects once the save folder has been changed (null while choosing the folder)
		static ProjectCopier projectCopier;
		static bool isCopying;

		public static void Open()
		{
			navigator.Start(SavePaths.ProjectDataPath);
			ResetScroll();
			Seb.SebVis.UI.UI.GetScrollbarState(ID_ShortcutsScrollView).scrollY = 0;
			openedThisFrame = true;
			projectCopier = null;
			isCopying = false;
		}

		// Projects used to be saved in a different folder by default, so offer to copy them if there are none in the new folder yet.
		// Returns false if there is nothing to copy.
		public static bool TryOpenForPreviousProjects()
		{
			if (SavePaths.PreviousDefaultProjectsPath == null || ProjectCopier.ContainsProjects(SavePaths.ProjectsPath)) return false;

			ProjectCopier copier = new(SavePaths.PreviousDefaultProjectsPath, SavePaths.ProjectDataPath, SavePaths.ProjectsPath);
			if (copier.ProjectNames.Length == 0) return false;

			projectCopier = copier;
			isCopying = false;
			return true;
		}

		// Returns true once the popup should be closed
		public static bool Draw() => projectCopier == null ? DrawFolderSelection() : DrawCopyProjects();

		static bool DrawFolderSelection()
		{
			DrawSettings.UIThemeDLS theme = DrawSettings.ActiveUITheme;
			bool close = false;
			pathToOpen = null;
			ignoreInputs = openedThisFrame || Seb.SebVis.UI.UI.GetScrollbarState(ID_FoldersScrollView).isDragging || Seb.SebVis.UI.UI.GetScrollbarState(ID_ShortcutsScrollView).isDragging;

			Seb.SebVis.UI.UI.StartNewLayer();
			Seb.SebVis.UI.UI.DrawFullscreenPanel(theme.MenuBackgroundOverlayCol);

			using (Seb.SebVis.UI.UI.BeginBoundsScope(true))
			using (Seb.SebVis.UI.UI.BeginDisabledScope(openedThisFrame)) // don't let the click that opened the popup also press one of its buttons
			{
				Draw.ID panelID = Seb.SebVis.UI.UI.ReservePanel();
				Vector2 topLeft = Seb.SebVis.UI.UI.Centre + new Vector2(-Width / 2, 20);
				float spacing = UILayoutHelper.DefaultSpacing;

				// ---- Title and current folder ----
				MenuHelper.DrawLeftAlignTextWithBackground("CHOOSE SAVE FOLDER", topLeft, new Vector2(Width, 2.3f), Anchor.TopLeft, ColHelper.MakeCol("#3CD168"), ColHelper.MakeCol("#1D1D1D"), true);
				string currentPath = ShortenPath(navigator.CurrentPath, Width - TextPad * 2);
				MenuHelper.DrawLeftAlignTextWithBackground(currentPath, Seb.SebVis.UI.UI.PrevBounds.BottomLeft + Vector2.down * spacing, new Vector2(Width, 2.3f), Anchor.TopLeft, Color.white, ColHelper.MakeCol255(20));

				// ---- Shortcuts (drives, etc.) and list of folders ----
				Vector2 listTopLeft = Seb.SebVis.UI.UI.PrevBounds.BottomLeft + Vector2.down * spacing;
				Seb.SebVis.UI.UI.DrawScrollView(ID_ShortcutsScrollView, listTopLeft, new Vector2(ShortcutsWidth, ListHeight), RowSpacing, Anchor.TopLeft, theme.ScrollTheme, drawShortcut, navigator.Shortcuts.Length);

				Vector2 foldersTopLeft = listTopLeft + Vector2.right * (ShortcutsWidth + spacing);
				Vector2 foldersSize = new(Width - ShortcutsWidth - spacing, ListHeight);
				foldersBounds = Bounds2D.CreateFromTopLeftAndSize(foldersTopLeft, foldersSize);
				Seb.SebVis.UI.UI.DrawScrollView(ID_FoldersScrollView, foldersTopLeft, foldersSize, Anchor.TopLeft, theme.ScrollTheme, drawFolders);

				// ---- Info ----
				Vector2 infoPos = listTopLeft + new Vector2(TextPad, -(ListHeight + 1.75f));
				const string infoPrefix = "Projects will be saved in: ";
				float prefixWidth = CalculateTextWidth(infoPrefix);
				string savePath = ShortenPath(SavePaths.GetProjectsPathForSaveFolder(navigator.CurrentPath), Width - TextPad * 2 - prefixWidth);
				MenuHelper.DrawText(infoPrefix + savePath, infoPos, Anchor.TextCentreLeft, Color.white);

				bool hasError = !string.IsNullOrEmpty(navigator.ErrorMessage);
				string message = hasError ? ShortenEnd(navigator.ErrorMessage, Width - TextPad * 2) : "Note: existing projects stay in the previous folder, but can be copied.";
				MenuHelper.DrawText(message, infoPos + Vector2.down * 2, Anchor.TextCentreLeft, hasError ? Color.yellow : new Color(1, 1, 1, 0.5f));

				// ---- Buttons ----
				Vector2 buttonsTopLeft = infoPos + new Vector2(-TextPad, -3.75f);
				int buttonIndex = Seb.SebVis.UI.UI.HorizontalButtonGroup(buttonNames, theme.MainMenuButtonTheme, buttonsTopLeft, Width, spacing, 0, Anchor.TopLeft);

				if (buttonIndex == 0 || KeyboardShortcuts.CancelShortcutTriggered) close = true;
				else if (buttonIndex == 1) close = TrySelect(null);
				else if (buttonIndex == 2) close = TrySelect(navigator.CurrentPath);

				MenuHelper.DrawReservedMenuPanel(panelID, Seb.SebVis.UI.UI.GetCurrentBoundsScope());
			}

			if (pathToOpen != null && navigator.TryOpen(pathToOpen)) ResetScroll();

			openedThisFrame = false;
			return close;
		}

		static bool TrySelect(string folder)
		{
			string previousProjectsPath = SavePaths.ProjectsPath;

			if (!Main.TrySetSaveFolder(folder, out string error))
			{
				navigator.SetErrorMessage("Can't save in this folder: " + error);
				return false;
			}

			// Keep the popup open if there are any projects to copy from the previous folder
			ProjectCopier copier = new(previousProjectsPath, SavePaths.ProjectDataPath, SavePaths.ProjectsPath);
			if (copier.ProjectNames.Length == 0) return true;

			projectCopier = copier;
			return false;
		}

		static bool DrawCopyProjects()
		{
			DrawSettings.UIThemeDLS theme = DrawSettings.ActiveUITheme;
			int numProjects = projectCopier.ProjectNames.Length;
			bool isFinished = projectCopier.IsFinished; // (only read once, since it's updated from another thread)
			string message;
			string details = string.Empty;
			Color detailsCol = new(1, 1, 1, 0.5f);
			ReadOnlySpan<string> buttons = [];

			if (!isCopying)
			{
				message = $"Copy existing projects ({numProjects}) to the new folder?";
				details = "The originals will be kept in the previous folder.";
				if (projectCopier.NumAlreadyExisting > 0) details = $"The originals will be kept. Skipped (name already exists): {projectCopier.NumAlreadyExisting}";
				buttons = copyOfferButtonNames;
			}
			else if (!isFinished)
			{
				message = $"Copying projects: {projectCopier.NumProcessed} / {numProjects}";
			}
			else
			{
				int numFailed = projectCopier.FailedProjects.Count;
				message = $"Projects copied: {numProjects - numFailed} / {numProjects}";
				if (numFailed > 0)
				{
					details = ShortenEnd("Failed to copy: " + string.Join(", ", projectCopier.FailedProjects), CopyPanelWidth);
					detailsCol = Color.yellow;
				}

				buttons = copyFinishedButtonNames;
			}

			Seb.SebVis.UI.UI.StartNewLayer();
			Seb.SebVis.UI.UI.DrawFullscreenPanel(theme.MenuBackgroundOverlayCol);

			using (Seb.SebVis.UI.UI.BeginBoundsScope(true))
			{
				Draw.ID panelID = Seb.SebVis.UI.UI.ReservePanel();
				MenuHelper.DrawText(message, Seb.SebVis.UI.UI.Centre + Vector2.up * 3, Anchor.TextCentre, Color.white);
				MenuHelper.DrawText(details, Seb.SebVis.UI.UI.Centre + Vector2.up * 0.5f, Anchor.TextCentre, detailsCol);

				Vector2 buttonsTopLeft = Seb.SebVis.UI.UI.Centre + new Vector2(-CopyPanelWidth / 2, -1.75f);
				int buttonIndex = -1;
				if (buttons.Length > 0) buttonIndex = Seb.SebVis.UI.UI.HorizontalButtonGroup(buttons, [], theme.MainMenuButtonTheme, buttonsTopLeft, CopyPanelWidth, UILayoutHelper.DefaultSpacing, 0, Anchor.TopLeft);

				Bounds2D bounds = Bounds2D.CreateFromCentreAndSize(Seb.SebVis.UI.UI.Centre, new Vector2(CopyPanelWidth, 9));
				MenuHelper.DrawReservedMenuPanel(panelID, bounds);

				if (!isCopying)
				{
					if (buttonIndex == 0 || KeyboardShortcuts.CancelShortcutTriggered) return true;
					if (buttonIndex == 1 || KeyboardShortcuts.ConfirmShortcutTriggered)
					{
						isCopying = true;
						projectCopier.Start();
					}

					return false;
				}

				return isFinished && (buttonIndex == 0 || KeyboardShortcuts.CancelShortcutTriggered || KeyboardShortcuts.ConfirmShortcutTriggered);
			}
		}

		static void DrawShortcut(Vector2 topLeft, float width, int index, bool isLayoutPass)
		{
			(string name, string path) = navigator.Shortcuts[index];
			if (DrawRow(name, topLeft, width, path == navigator.CurrentPath)) pathToOpen = path;
		}

		static void DrawFolders(Vector2 topLeft, float width, bool isLayoutPass)
		{
			bool hasParent = navigator.ParentPath != null;
			int parentRowCount = hasParent ? 1 : 0;
			int rowCount = navigator.FolderNames.Length + parentRowCount;
			const float rowOffset = RowHeight + RowSpacing;

			// Some folders have thousands of subfolders, so only draw the rows which are visible. The invisible panel lets the scroll view know the full height.
			Seb.SebVis.UI.UI.DrawPanel(topLeft, new Vector2(width, Mathf.Max(0, rowCount * rowOffset - RowSpacing)), Color.clear, Anchor.TopLeft);
			if (isLayoutPass) return;

			int firstRow = Math.Max(0, (int)((topLeft.y - foldersBounds.Top) / rowOffset) - 1);
			int lastRow = Math.Min(rowCount - 1, (int)((topLeft.y - foldersBounds.Bottom) / rowOffset) + 1);

			for (int i = firstRow; i <= lastRow; i++)
			{
				bool isParentRow = hasParent && i == 0;
				string name = isParentRow ? ".." : navigator.FolderNames[i - parentRowCount];

				if (DrawRow(name, topLeft + Vector2.down * (i * rowOffset), width, false))
				{
					pathToOpen = isParentRow ? navigator.ParentPath : navigator.GetSubfolderPath(name);
				}
			}
		}

		static bool DrawRow(string text, Vector2 topLeft, float width, bool highlighted)
		{
			DrawSettings.UIThemeDLS theme = DrawSettings.ActiveUITheme;
			ButtonTheme buttonTheme = highlighted ? theme.ChipLibraryChipToggleOn : theme.ChipLibraryChipToggleOff;
			return Seb.SebVis.UI.UI.Button(ShortenEnd(text, width - TextPad * 2), buttonTheme, topLeft, new Vector2(width, RowHeight), true, false, false, Anchor.TopLeft, true, TextPad, ignoreInputs);
		}

		static void ResetScroll() => Seb.SebVis.UI.UI.GetScrollbarState(ID_FoldersScrollView).scrollY = 0;

		static float CalculateTextWidth(string text) => CalculateTextWidth(text, DrawSettings.ActiveUITheme.FontSizeRegular);

		static float CalculateTextWidth(string text, float fontSize) => Seb.SebVis.UI.UI.CalculateTextSize(text, fontSize, DrawSettings.ActiveUITheme.FontRegular).x;

		// Remove characters from the start of the path until it fits in the given width (since the end is the most relevant part)
		public static string ShortenPath(string path, float maxWidth) => ShortenPath(path, maxWidth, DrawSettings.ActiveUITheme.FontSizeRegular);

		public static string ShortenPath(string path, float maxWidth, float fontSize)
		{
			string shortened = path;
			for (int i = 1; i < path.Length && CalculateTextWidth(shortened, fontSize) > maxWidth; i++)
			{
				shortened = "..." + path[i..];
			}

			return shortened;
		}

		static string ShortenEnd(string text, float maxWidth)
		{
			string shortened = text;
			for (int length = text.Length - 1; length > 0 && CalculateTextWidth(shortened) > maxWidth; length--)
			{
				shortened = text[..length] + "...";
			}

			return shortened;
		}
	}
}
