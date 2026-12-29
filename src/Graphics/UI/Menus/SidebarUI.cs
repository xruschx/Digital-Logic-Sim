using System;
using System.Collections.Generic;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Interaction;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers.Input;
using DigitalLogicSimEvoMod.Seb.SebVis;
using DigitalLogicSimEvoMod.Seb.SebVis.UI;
using DigitalLogicSimEvoMod.Seb.Types;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	// Menu button and list of starred chips on the right side of the screen. Can be chosen in the preferences as an alternative to the bottom bar.
	public static class SidebarUI
	{
		const float minWidth = 16;
		const float panelPad = 0.5f;

		const float menuButtonPadY = 0.3f;
		const float entryHeight = 2;
		const float entryTextPad = 1;
		const float nestedInset = 1.75f;
		const float arrowRegionWidth = 2;
		const float tooltipSpacing = 0.5f;

		static readonly UIHandle ID_ScrollView = new("Sidebar_ScrollView");
		static readonly Seb.SebVis.UI.UI.ScrollViewDrawElementFunc drawEntry = DrawEntry;

		// ---- State ----
		static readonly HashSet<ChipCollection> openCollections = [];
		static bool chipsEnabled;
		static bool ignoreInputs;

		static Project project => Project.ActiveProject;

		public static bool IsEnabled => project.description.Prefs_StarredChipsLocation == PreferencesMenu.StarredChipsLocation_Sidebar;

		// Width of the region at the right of the screen which is covered by the sidebar
		public static float Width => IsEnabled ? CalculateWidth() : 0;

		// Draw from the bottom of the screen up to the given height (it only takes up as much of the width as needed)
		public static void Draw(float top)
		{
			ScrollViewTheme scrollTheme = DrawSettings.ActiveUITheme.ScrollTheme;
			bool inOtherMenu = UIDrawer.ActiveMenu is not (UIDrawer.MenuType.BottomBarMenuPopup or UIDrawer.MenuType.None);
			chipsEnabled = !inOtherMenu && project.CanEditViewedChip;
			ignoreInputs = inOtherMenu || ContextMenu.HasFocus() || InputHelper.IsMouseHeld(MouseButton.Middle) || Seb.SebVis.UI.UI.GetScrollbarState(ID_ScrollView).isDragging;

			Bounds2D bounds = new(new Vector2(Seb.SebVis.UI.UI.Width - Width, 0), new Vector2(Seb.SebVis.UI.UI.Width, top));
			Seb.SebVis.UI.UI.DrawPanel(bounds, DrawSettings.ActiveUITheme.StarredBarCol);
			// (aligned with the entries of the list)
			BottomBarUI.DrawMenuButton(bounds.TopLeft + new Vector2(panelPad + scrollTheme.padding, -menuButtonPadY), Anchor.TopLeft, !inOtherMenu, ignoreInputs);

			Vector2 listTopLeft = new(bounds.Left + panelPad, Seb.SebVis.UI.UI.PrevBounds.Bottom);
			Vector2 listSize = new(bounds.Width - panelPad * 2, listTopLeft.y - bounds.Bottom - panelPad);
			Seb.SebVis.UI.UI.DrawScrollView(ID_ScrollView, listTopLeft, listSize, UILayoutHelper.DefaultSpacing, Anchor.TopLeft, scrollTheme, drawEntry, project.description.StarredList.Count, true);
		}

		static void DrawEntry(Vector2 topLeft, float width, int index, bool isLayoutPass)
		{
			StarredItem starred = project.description.StarredList[index];

			if (!starred.IsCollection)
			{
				DrawChipEntry(starred.Name, topLeft, width, false, isLayoutPass);
				return;
			}

			ChipCollection collection = project.GetChipCollection(starred.Name);
			DrawCollectionEntry(collection, topLeft, width, isLayoutPass);

			if (openCollections.Contains(collection))
			{
				foreach (string chipName in collection.Chips)
				{
					Vector2 chipTopLeft = new(topLeft.x + nestedInset, Seb.SebVis.UI.UI.PrevBounds.Bottom - UILayoutHelper.DefaultSpacing);
					DrawChipEntry(chipName, chipTopLeft, width - nestedInset, true, isLayoutPass);
				}
			}
		}

		static void DrawCollectionEntry(ChipCollection collection, Vector2 topLeft, float width, bool isLayoutPass)
		{
			ButtonTheme theme = DrawSettings.ActiveUITheme.ChipLibraryCollectionToggleOff;

			if (DrawEntryButton(collection.Name, theme, topLeft, width, chipsEnabled))
			{
				// Take first item from collection without opening
				if (collection.Chips.Count > 0 && KeyboardShortcuts.TakeFirstFromCollectionModifierHeld)
				{
					project.controller.StartPlacing(collection.Chips[0]);
				}
				else if (!openCollections.Remove(collection))
				{
					openCollections.Add(collection);
				}
			}

			Bounds2D bounds = Seb.SebVis.UI.UI.PrevBounds;
			string arrow = openCollections.Contains(collection) ? "\u25bc" : "\u25b6";
			Color arrowCol = theme.textCols.GetCol(MouseIsOverEntry(bounds) && !ignoreInputs, InputHelper.IsMouseHeld(MouseButton.Left), chipsEnabled);
			Seb.SebVis.UI.UI.DrawTextOverlay(arrow, theme.font, theme.fontSize, bounds.CentreRight + Vector2.left * entryTextPad, Anchor.TextCentreRight, arrowCol);

			if (!isLayoutPass) HandleContextMenuInput(collection.Name, bounds, true, false);
		}

		static void DrawChipEntry(string chipName, Vector2 topLeft, float width, bool isInsideCollection, bool isLayoutPass)
		{
			bool enabled = chipsEnabled && project.ViewedChip.CanAddSubchip(chipName);

			if (DrawEntryButton(chipName, DrawSettings.ActiveUITheme.ChipLibraryChipToggleOff, topLeft, width, enabled))
			{
				project.controller.StartPlacing(chipName);
			}

			if (isLayoutPass) return;

			Bounds2D bounds = Seb.SebVis.UI.UI.PrevBounds;
			HandleContextMenuInput(chipName, bounds, false, isInsideCollection);

			if (!ignoreInputs && MouseIsOverEntry(bounds))
			{
				ChipTooltipUI.Show(chipName, new Vector2(Seb.SebVis.UI.UI.Width - Width - tooltipSpacing, bounds.Centre.y), Anchor.CentreRight);
			}
		}

		static bool DrawEntryButton(string text, ButtonTheme theme, Vector2 topLeft, float width, bool enabled)
		{
			return Seb.SebVis.UI.UI.Button(text, theme, topLeft, new Vector2(width, entryHeight), enabled, false, false, Anchor.TopLeft, true, entryTextPad, ignoreInputs);
		}

		static void HandleContextMenuInput(string name, Bounds2D bounds, bool isCollection, bool isInsideCollection)
		{
			if (!ignoreInputs && InputHelper.IsMouseDownThisFrame(MouseButton.Right) && MouseIsOverEntry(bounds))
			{
				ContextMenu.OpenBottomBarContextMenu(name, isCollection, isInsideCollection);
			}
		}

		// Entries may be partially (or entirely) scrolled out of view, so must also test if inside the mask of the scroll view
		static bool MouseIsOverEntry(Bounds2D bounds) => Seb.SebVis.UI.UI.MouseInsideBounds(bounds) && Seb.SebVis.Draw.IsPointInsideActiveMask(InputHelper.MousePos);

		// Make sidebar wide enough for the longest name (including chips inside of closed collections, so that the width doesn't change when opening them)
		static float CalculateWidth()
		{
			ButtonTheme theme = DrawSettings.ActiveUITheme.ChipLibraryChipToggleOff;
			float maxEntryWidth = 0;

			foreach (StarredItem starred in project.description.StarredList)
			{
				AddEntry(starred.Name, starred.IsCollection ? arrowRegionWidth : 0);
				if (!starred.IsCollection) continue;

				foreach (string chipName in project.GetChipCollection(starred.Name).Chips)
				{
					AddEntry(chipName, nestedInset);
				}
			}

			ScrollViewTheme scrollTheme = DrawSettings.ActiveUITheme.ScrollTheme;
			return Mathf.Max(minWidth, maxEntryWidth + scrollTheme.padding * 2 + scrollTheme.scrollBarWidth + panelPad * 2);

			void AddEntry(string text, float extraWidth)
			{
				float textWidth = Seb.SebVis.Draw.CalculateTextBoundsSize(text.AsSpan(), theme.fontSize, theme.font).x;
				maxEntryWidth = Mathf.Max(maxEntryWidth, textWidth + entryTextPad * 2 + extraWidth);
			}
		}

		public static void Reset() => openCollections.Clear();
	}
}
