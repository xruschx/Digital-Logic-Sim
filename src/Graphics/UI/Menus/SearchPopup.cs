using System;
using System.Collections.Generic;
using System.Linq;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Interaction;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers.Input;
using DigitalLogicSimEvoMod.Seb.SebVis;
using DigitalLogicSimEvoMod.Seb.SebVis.UI;
using DigitalLogicSimEvoMod.Seb.Types;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	public static class SearchPopup
	{
		static readonly UIHandle ID_SearchInput = new("SearchPopup_SearchInput");
		static readonly UIHandle ID_Scrollbar = new("SearchPopup_Scrollbar");
		static readonly Func<string, bool> searchStringValidator = ValidateSearchInput;

		static string[] allChipNames;
		static string[] filteredChipNames;
		static readonly Seb.SebVis.UI.UI.ScrollViewDrawElementFunc drawChipSearchEntry = DrawChipSearchEntry;
		static int menuOpenedFrame;

		static readonly List<string> recentChipNames = [];

		public static void DrawMenu()
		{
			MenuHelper.DrawBackgroundOverlay();
			Draw.ID panelID = Seb.SebVis.UI.UI.ReservePanel();

			using (Seb.SebVis.UI.UI.BeginBoundsScope(true))
			{
				InputFieldTheme inputTheme = MenuHelper.Theme.ChipNameInputField;
				(Vector2 inputFieldSize, float inputFieldTextPad) = ChipSaveMenu.GetTextInputSize();
				inputFieldSize.x += 6f;

				float height = Seb.SebVis.UI.UI.Height * 0.93f;
				float width = inputFieldSize.x;
				Vector2 topLeft = new(Seb.SebVis.UI.UI.Centre.x - width / 2, height);

				// Draw search bar
				Seb.SebVis.UI.UI.InputField(ID_SearchInput, inputTheme, topLeft, inputFieldSize, string.Empty, Anchor.TopLeft, inputFieldTextPad, searchStringValidator, true);
				topLeft = Seb.SebVis.UI.UI.PrevBounds.BottomLeft + Vector2.down * 2;

				// Draw scroll view
				Seb.SebVis.UI.UI.DrawScrollView(ID_Scrollbar, topLeft, new Vector2(width, Seb.SebVis.UI.UI.Height * 0.7f), UILayoutHelper.DefaultSpacing, Anchor.TopLeft, ActiveUITheme.ScrollTheme, drawChipSearchEntry, filteredChipNames.Length);

				// Draw background panel
				MenuHelper.DrawReservedMenuPanel(panelID, Seb.SebVis.UI.UI.GetCurrentBoundsScope());
			}

			// ---- keyboard shortcuts ----
			if (KeyboardShortcuts.ConfirmShortcutTriggered)
			{
				foreach (string chipName in filteredChipNames)
				{
					// Open first openable chip on shift/control+enter
					if ((InputHelper.ShiftIsHeld || InputHelper.ShortcutModifierIsHeld) && !Project.ActiveProject.chipLibrary.IsBuiltinChip(chipName))
					{
						OpenChip(chipName);
						return;
					}
					// Use first usable chip on enter

					if (Project.ActiveProject.ViewedChip.CanAddSubchip(chipName))
					{
						UseChip(chipName);
						return;
					}
				}
			}
			else if (KeyboardShortcuts.CancelShortcutTriggered || (KeyboardShortcuts.SearchShortcutTriggered && Time.frameCount > menuOpenedFrame))
			{
				UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
			}
		}

		static void DrawChipSearchEntry(Vector2 topLeft, float width, int index, bool isLayoutPass)
		{
			Bounds2D entryBounds = Bounds2D.CreateFromTopLeftAndSize(topLeft, new Vector2(width, ButtonHeight));
			bool offscreen = entryBounds.Top < 0 || entryBounds.Bottom > Seb.SebVis.UI.UI.Height;

			if (!isLayoutPass && !offscreen)
			{
				string chipName = filteredChipNames[index];
				const float nameWidth = 22f;

				// Draw chip name (drawn as non-interactive button)
				ButtonTheme nameTheme = ActiveUITheme.ChipLibraryChipToggleOn;
				Seb.SebVis.UI.UI.Button(chipName, nameTheme, topLeft, new Vector2(nameWidth, ButtonHeight), true, false, false, Anchor.TopLeft, true, 1, true);

				// Draw buttons
				Vector2 buttonsTopLeft = topLeft + Vector2.right * (nameWidth + DefaultButtonSpacing);
				float buttonsWidth = width - (buttonsTopLeft.x - topLeft.x);
				bool canPlaceChip = Project.ActiveProject.ViewedChip.CanAddSubchip(chipName);
				bool canOpenChip = !Project.ActiveProject.chipLibrary.IsBuiltinChip(chipName);


				bool isStarred = Project.ActiveProject.description.IsStarred(chipName, false);
				int buttonIndex = MenuHelper.DrawButtonTriplet("USE", "OPEN", isStarred ? "UN-STAR" : "STAR", buttonsTopLeft, buttonsWidth, false, canPlaceChip, canOpenChip);


				if (buttonIndex == 0) UseChip(chipName);
				else if (buttonIndex == 1) OpenChip(chipName);
				else if (buttonIndex == 2)
				{
					Project.ActiveProject.SetStarred(chipName, !isStarred, false);
				}
			}

			// Override bounds so can skip drawing if offscreen or in layout pass
			Seb.SebVis.UI.UI.OverridePreviousBounds(entryBounds);
		}

		static void CreateFilteredChipsList(string searchString)
		{
			// Empty search string, so show all chips
			if (string.IsNullOrWhiteSpace(searchString))
			{
				// Remove deleted/renamed chip names from recent chips list
				for (int i = recentChipNames.Count - 1; i >= 0; i--)
				{
					if (!Project.ActiveProject.chipLibrary.HasChip(recentChipNames[i])) recentChipNames.RemoveAt(i);
				}

				// Get all chip names, with recently opened chips (or those used from the search menu) orderered first; thereafter alphabetically
				HashSet<string> remainingChipNames = new(allChipNames);
				remainingChipNames.ExceptWith(recentChipNames);

				List<string> sortedList = remainingChipNames.ToList();
				sortedList.Sort(StringComparer.CurrentCulture);
				sortedList.Reverse();
				sortedList.AddRange(recentChipNames);
				sortedList.Reverse();
				filteredChipNames = sortedList.ToArray();
				return;
			}

			string searchString_Lenient = LenientString(searchString);

			// Priority 1) exact match from start of name
			HashSet<string> startsWith = new(allChipNames.Where(s => s.StartsWith(searchString, ChipDescription.NameComparison)));
			// Priority 2) match from start of name, but more lenient by ignoring things like spaces and dashes
			HashSet<string> startsWith_Lenient = new(allChipNames.Where(s => LenientString(s).StartsWith(searchString_Lenient, ChipDescription.NameComparison)));
			// Priority 3) exact match from anywhere in name
			HashSet<string> contains = new(allChipNames.Where(s => s.Contains(searchString, ChipDescription.NameComparison)));
			// Todo: fuzzy search?

			startsWith_Lenient.ExceptWith(startsWith);
			contains.ExceptWith(startsWith);
			contains.ExceptWith(startsWith_Lenient);

			List<string> all = ToSortedList(startsWith);
			all.AddRange(ToSortedList(startsWith_Lenient));
			all.AddRange(ToSortedList(contains));
			filteredChipNames = all.ToArray();

			static string LenientString(string s)
			{
				// Ignore easily misremembered aspects of name, like spaces and dashes
				return s.Replace("-", "").Replace(" ", "");
			}

			static List<string> ToSortedList(HashSet<string> set)
			{
				List<string> list = set.ToList();
				list.Sort((a, b) => a.Length.CompareTo(b.Length));
				return list;
			}
		}

		static bool ValidateSearchInput(string text)
		{
			if (Time.frameCount == menuOpenedFrame) return false;
			if (!ChipSaveMenu.ValidateChipNameInput(text)) return false;

			CreateFilteredChipsList(text.Trim());
			return true;
		}

		public static void OnMenuOpened()
		{
			menuOpenedFrame = Time.frameCount;
			InputFieldState inputField = Seb.SebVis.UI.UI.GetInputFieldState(ID_SearchInput);
			inputField.ClearText();

			allChipNames = Project.ActiveProject.chipLibrary.allChips.Select(c => c.Name).ToArray();
			CreateFilteredChipsList(string.Empty);
		}

		static void UseChip(string chipName)
		{
			AddRecentChip(chipName);
			Project.ActiveProject.controller.StartPlacing(chipName);
			UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
		}


		static void OpenChip(string chipName)
		{
			Project project = Project.ActiveProject;

			if (project.ActiveChipHasUnsavedChanges())
			{
				UnsavedChangesPopup.OpenPopup(OpenChipIfConfirmed);
			}
			else
			{
				OpenChipIfConfirmed(true);
			}

			void OpenChipIfConfirmed(bool confirm)
			{
				if (confirm)
				{
					project.LoadDevChipOrCreateNewIfDoesntExist(chipName);
					UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
				}
			}
		}

		public static void AddRecentChip(string chipName)
		{
			recentChipNames.Remove(chipName);
			recentChipNames.Add(chipName);
		}

		public static void ClearRecentChips() => recentChipNames.Clear();

		public static void Reset()
		{
		}
	}
}