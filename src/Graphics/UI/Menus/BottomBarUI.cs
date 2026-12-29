using System;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Interaction;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers;
using DigitalLogicSimEvoMod.Seb.Helpers.Input;
using DigitalLogicSimEvoMod.Seb.SebVis;
using DigitalLogicSimEvoMod.Seb.SebVis.UI;
using DigitalLogicSimEvoMod.Seb.Types;

namespace DigitalLogicSimEvoMod.Graphics.UI.Menus
{
	public static class BottomBarUI
	{
		const float barHeight = 3;
		const float padY = 0.3f;
		const float buttonSpacing = 0.25f;
		const float buttonHeight = barHeight - padY * 2;
		const float scrollbarHeight = 0.8f;
		const float minScrollHandleWidth = 4;
		const float tooltipSpacing = 0.5f;

		const string shortcutTextCol = "<color=#666666ff>";

		static readonly string[] menuButtonNames =
		[
			$"NEW CHIP            {shortcutTextCol}{InputHelper.ShortcutModifierName}+N",
			$"SAVE CHIP           {shortcutTextCol}{InputHelper.ShortcutModifierName}+Shift+S",
			$"SAVE STATE          {shortcutTextCol}{InputHelper.ShortcutModifierName}+S",
			$"FIND CHIP           {shortcutTextCol}{InputHelper.ShortcutModifierName}+F",
			$"LIBRARY             {shortcutTextCol}{InputHelper.ShortcutModifierName}+L",
			$"PREFS               {shortcutTextCol}{InputHelper.ShortcutModifierName}+P",
			$"SIDEBAR/BOTTOM BAR  {shortcutTextCol}{InputHelper.ShortcutModifierName}+B",
			$"QUIT                {shortcutTextCol}{InputHelper.ShortcutModifierName}+Q"
		];

		const int NewChipButtonIndex = 0;
		const int SaveChipButtonIndex = 1;
		const int SaveStateButtonIndex = 2;
		const int FindChipButtonIndex = 3;
		const int LibraryButtonIndex = 4;
		const int OptionsButtonIndex = 5;
		const int SidebarButtonIndex = 6;
		const int QuitButtonIndex = 7;

		// ---- State ----
		static float scrollX;
		static float chipBarTotalWidthLastFrame;
		static bool chipBarOverflows; // true if there are too many chips to fit on the screen
		static bool isDraggingScrollbar;
		static float scrollbarDragOffset;
		static bool isDraggingChipBar;
		static float mouseDragPrev;
		static bool closeActiveCollectionMultiModeExit;

		static int toggleMenuFrame;
		static int collectionInteractFrame;
		static ChipCollection activeCollection;
		static Vector2 collectionPopupBottomLeft;
		static Bounds2D barBounds_ScreenSpace;
		static Bounds2D menuButtonBounds;

		// Height of the bar, including the scrollbar below the buttons (which is only displayed if needed).
		// Note: there is no bottom bar while the sidebar is enabled, since that contains the menu button as well.
		public static float Height => SidebarUI.IsEnabled ? 0 : barHeight + ScrollbarRegionHeight;
		static float ScrollbarRegionHeight => chipBarOverflows ? scrollbarHeight + padY : 0;

		static bool MenuButtonsAndShortcutsEnabled => Project.ActiveProject.CanEditViewedChip;

		public static void DrawUI(Project project)
		{
			if (SidebarUI.IsEnabled) Reset();
			else if (UIDrawer.IsLargeMenu(UIDrawer.ActiveMenu)) CancelInteraction();
			else DrawBottomBar(project);

			if (UIDrawer.ActiveMenu == UIDrawer.MenuType.BottomBarMenuPopup)
			{
				DrawPopupMenu();
			}

			if (UIDrawer.ActiveMenu is UIDrawer.MenuType.BottomBarMenuPopup or UIDrawer.MenuType.None)
			{
				HandleKeyboardShortcuts();
			}
		}

		static void DrawPopupMenu()
		{
			ButtonTheme theme = DrawSettings.ActiveUITheme.MenuPopupButtonTheme;
			const float textPad = 0.5f;
			float menuWidth = 0;
			foreach (string text in menuButtonNames)
			{
				menuWidth = Mathf.Max(menuWidth, Draw.CalculateTextBoundsSize(text.AsSpan(), theme.fontSize, theme.font).x + textPad * 2);
			}

			Vector2 size = new(menuWidth, buttonHeight);
			Vector2 pos = new(buttonSpacing, Height + buttonSpacing);
			if (SidebarUI.IsEnabled)
			{
				// Open to the left of the sidebar, starting at the height of the menu button
				pos.x = Seb.SebVis.UI.UI.Width - SidebarUI.Width - buttonSpacing - menuWidth;
				pos.y = menuButtonBounds.Top - buttonSpacing - buttonHeight * menuButtonNames.Length;
			}

			Draw.ID panelID = Seb.SebVis.UI.UI.ReservePanel();

			using (Seb.SebVis.UI.UI.BeginBoundsScope(true))
			{
				for (int i = menuButtonNames.Length - 1; i >= 0; i--)
				{
					bool buttonEnabled = MenuButtonsAndShortcutsEnabled || i is QuitButtonIndex or OptionsButtonIndex or SaveStateButtonIndex or SidebarButtonIndex;
					string text = menuButtonNames[i];
					if (Seb.SebVis.UI.UI.Button(text, theme, pos, size, buttonEnabled, false, false, Anchor.BottomLeft, true, textPad))
					{
						ButtonPressed(i);
					}

					pos = Seb.SebVis.UI.UI.PrevBounds.TopLeft;
				}

				Bounds2D uiBounds = Seb.SebVis.UI.UI.GetCurrentBoundsScope();
				Seb.SebVis.UI.UI.ModifyPanel(panelID, uiBounds.Centre, uiBounds.Size + Vector2.one * (buttonSpacing * 2), Color.white);
			}

			// Close if clicked nothing or pressed esc
			if (UIDrawer.ActiveMenu is UIDrawer.MenuType.BottomBarMenuPopup)
			{
				if (InputHelper.IsAnyMouseButtonDownThisFrame_IgnoreConsumed() && Time.frameCount != toggleMenuFrame)
				{
					UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
				}

				if (KeyboardShortcuts.CancelShortcutTriggered)
				{
					UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
				}
			}

			static void ButtonPressed(int i)
			{
				if (i == NewChipButtonIndex) CreateNewChip();
				else if (i == SaveChipButtonIndex) OpenSaveMenu();
				else if (i == SaveStateButtonIndex) SaveState();
				else if (i == FindChipButtonIndex) OpenSearchMenu();
				else if (i == LibraryButtonIndex) OpenLibraryMenu();
				else if (i == OptionsButtonIndex) OpenPreferencesMenu();
				else if (i == SidebarButtonIndex) ToggleSidebar();
				else if (i == QuitButtonIndex) ExitToMainMenu();
			}
		}

		static void DrawBottomBar(Project project)
		{
			Bounds2D bounds_UISpace = new(Vector2.zero, new Vector2(Seb.SebVis.UI.UI.Width, Height));
			barBounds_ScreenSpace = Seb.SebVis.UI.UI.UIToScreenSpace(bounds_UISpace);

			bool inOtherMenu = UIDrawer.ActiveMenu is not (UIDrawer.MenuType.BottomBarMenuPopup or UIDrawer.MenuType.None);
			DrawSettings.UIThemeDLS theme = DrawSettings.ActiveUITheme;
			// If mouse is over context menu, then ignore inputs (don't want to actually disable the buttons because the grey-out effect is distracting here)
			// Also if middle mouse is held (or the scrollbar is being dragged), as may be dragging the bar so don't want to select buttons
			bool ignoreInputs = ContextMenu.HasFocus() || InputHelper.IsMouseHeld(MouseButton.Middle) || isDraggingScrollbar;
			bool isRightClick = InputHelper.IsMouseDownThisFrame(MouseButton.Right);
			if (closeActiveCollectionMultiModeExit && !KeyboardShortcuts.MultiModeHeld)
			{
				closeActiveCollectionMultiModeExit = false;
				activeCollection = null;
			}

			Seb.SebVis.UI.UI.DrawPanel(bounds_UISpace, theme.StarredBarCol);

			// Menu toggle button
			float buttonPosY = ScrollbarRegionHeight + padY;
			DrawMenuButton(new Vector2(buttonSpacing, buttonPosY), Anchor.BottomLeft, !inOtherMenu, ignoreInputs);

			// Chips
			ButtonTheme buttonTheme = theme.ChipButton;
			float chipButtonsRegionStartX = Seb.SebVis.UI.UI.PrevBounds.Right + buttonSpacing;
			float chipButtonRegionWidth = Seb.SebVis.UI.UI.Width - chipButtonsRegionStartX;

			if (chipBarOverflows) DrawScrollbar(chipButtonRegionWidth, !inOtherMenu && !ContextMenu.HasFocus());
			else isDraggingScrollbar = false;

			using (Seb.SebVis.UI.UI.CreateMaskScopeMinMax(new Vector2(chipButtonsRegionStartX, 0), new Vector2(Seb.SebVis.UI.UI.Width, Height)))
			{
				bool chipButtonsEnabled = !inOtherMenu && project.CanEditViewedChip;

				// -- Chip bar drag/scroll input --
				if (MouseIsOverBar())
				{
					const float scrollSensitivity = 2;
					scrollX += Maths.AbsoluteMax(InputHelper.MouseScrollDelta.x, InputHelper.MouseScrollDelta.y) * -scrollSensitivity;
					if (InputHelper.IsMouseDownThisFrame(MouseButton.Middle))
					{
						isDraggingChipBar = true;
						mouseDragPrev = Seb.SebVis.UI.UI.ScreenToUISpace(InputHelper.MousePos).x;
					}
				}

				if (isDraggingChipBar)
				{
					float mouseDragNew = Seb.SebVis.UI.UI.ScreenToUISpace(InputHelper.MousePos).x;
					scrollX += mouseDragNew - mouseDragPrev;
					mouseDragPrev = mouseDragNew;
					if (InputHelper.IsMouseUpThisFrame(MouseButton.Middle))
					{
						isDraggingChipBar = false;
					}
				}

				// -- Draw --
				scrollX = Mathf.Clamp(scrollX, Mathf.Min(0, chipButtonRegionWidth - chipBarTotalWidthLastFrame), 0);
				float buttonPosX = chipButtonsRegionStartX + scrollX;
				float firstButtonLeft = buttonPosX;

				for (int i = 0; i < project.description.StarredList.Count; i++)
				{
					StarredItem starred = project.description.StarredList[i];
					bool isToggledOpenCollection = activeCollection != null && ChipDescription.NameMatch(starred.Name, activeCollection.Name);
					string buttonName = starred.GetDisplayStringForBottomBar(isToggledOpenCollection);

					float textOffsetX = 0;

					Vector2 buttonPos = new(buttonPosX, buttonPosY);
					Vector2 buttonSize = new(0.5f, buttonHeight);

					if (starred.IsCollection)
					{
						textOffsetX = -0.2f;
						buttonSize.x += -0.5f;
					}

					bool canAdd = starred.IsCollection || project.ViewedChip.CanAddSubchip(buttonName);

					if (Seb.SebVis.UI.UI.Button(buttonName, buttonTheme, buttonPos, buttonSize, chipButtonsEnabled && canAdd, true, false, Anchor.BottomLeft, textOffsetX: textOffsetX, ignoreInputs: ignoreInputs))
					{
						if (starred.IsCollection)
						{
							ChipCollection newActiveCollection = project.GetChipCollection(starred.Name);
							// Take first item from collection without opening
							if (newActiveCollection.Chips.Count > 0 && KeyboardShortcuts.TakeFirstFromCollectionModifierHeld)
							{
								project.controller.StartPlacing(newActiveCollection.Chips[0]);
								activeCollection = null;
							}
							// Open collection in popup
							else
							{
								collectionPopupBottomLeft = new Vector2(Seb.SebVis.UI.UI.PrevBounds.Left, Height);
								activeCollection = newActiveCollection == activeCollection ? null : newActiveCollection;
								collectionInteractFrame = Time.frameCount;
								closeActiveCollectionMultiModeExit = false;
							}
						}
						else
						{
							project.controller.StartPlacing(project.chipLibrary.GetChipDescription(starred.Name));
							activeCollection = null;
						}
					}
					else if (isRightClick && Seb.SebVis.UI.UI.MouseInsideBounds(Seb.SebVis.UI.UI.PrevBounds))
					{
						ContextMenu.OpenBottomBarContextMenu(starred.Name, starred.IsCollection, false);
					}
					else if (!starred.IsCollection && activeCollection == null && !ignoreInputs && Seb.SebVis.UI.UI.MouseInsideBounds(Seb.SebVis.UI.UI.PrevBounds) && Draw.IsPointInsideActiveMask(InputHelper.MousePos))
					{
						ChipTooltipUI.Show(starred.Name, new Vector2(Seb.SebVis.UI.UI.PrevBounds.Centre.x, Height + tooltipSpacing), Anchor.CentreBottom);
					}

					buttonPosX += Seb.SebVis.UI.UI.PrevBounds.Width + buttonSpacing;
				}

				// Record total width of all buttons to be used as scroll bounds for the next frame
				chipBarTotalWidthLastFrame = buttonPosX - firstButtonLeft;
			}


			DrawCollectionsPopup();
			chipBarOverflows = chipBarTotalWidthLastFrame > chipButtonRegionWidth;
		}

		// Button for opening/closing the popup menu (displayed in the bottom bar, or in the sidebar if that is enabled)
		public static void DrawMenuButton(Vector2 pos, Anchor anchor, bool enabled, bool ignoreInputs)
		{
			if (Seb.SebVis.UI.UI.Button("MENU", DrawSettings.ActiveUITheme.MenuButtonTheme, pos, new Vector2(1.5f, buttonHeight), enabled, true, false, anchor, ignoreInputs: ignoreInputs))
			{
				UIDrawer.ToggleBottomPopupMenu();
				toggleMenuFrame = Time.frameCount;
			}

			menuButtonBounds = Seb.SebVis.UI.UI.PrevBounds;
		}

		// Scrollbar for the chip buttons, displayed below them. Can be dragged, or clicked at any position to jump there.
		static void DrawScrollbar(float visibleWidth, bool canInteract)
		{
			ScrollViewTheme theme = DrawSettings.ActiveUITheme.ScrollTheme;
			Bounds2D bounds = new(new Vector2(buttonSpacing, padY), new Vector2(Seb.SebVis.UI.UI.Width - buttonSpacing, padY + scrollbarHeight));
			float handleWidth = Mathf.Max(minScrollHandleWidth, bounds.Width * visibleWidth / chipBarTotalWidthLastFrame);
			float handleRange = bounds.Width - handleWidth; // distance that the handle is able to move
			float scrollRange = chipBarTotalWidthLastFrame - visibleWidth;

			float mouseX = Seb.SebVis.UI.UI.ScreenToUISpace(InputHelper.MousePos).x;
			Bounds2D handleBounds = CalculateHandleBounds();
			bool mouseOverHandle = canInteract && Seb.SebVis.UI.UI.MouseInsideBounds(handleBounds);

			if (!canInteract || !InputHelper.IsMouseHeld(MouseButton.Left)) isDraggingScrollbar = false;

			if (canInteract && InputHelper.IsMouseDownThisFrame(MouseButton.Left) && Seb.SebVis.UI.UI.MouseInsideBounds(bounds))
			{
				isDraggingScrollbar = true;
				scrollbarDragOffset = mouseOverHandle ? mouseX - handleBounds.Centre.x : 0;
			}

			if (isDraggingScrollbar)
			{
				float handleLeft = mouseX - scrollbarDragOffset - handleWidth / 2;
				scrollX = -Mathf.Clamp((handleLeft - bounds.Left) / handleRange, 0, 1) * scrollRange;
				handleBounds = CalculateHandleBounds();
			}

			Color handleCol = isDraggingScrollbar ? theme.scrollBarColPressed : mouseOverHandle ? theme.scrollBarColHover : theme.scrollBarColNormal;
			Seb.SebVis.UI.UI.DrawPanel(bounds, theme.scrollBarColBackground);
			Seb.SebVis.UI.UI.DrawPanel(handleBounds, handleCol);

			Bounds2D CalculateHandleBounds()
			{
				float scrollT = Mathf.Clamp(-scrollX / scrollRange, 0, 1);
				Vector2 min = new(bounds.Left + scrollT * handleRange, bounds.Bottom);
				return new Bounds2D(min, min + new Vector2(handleWidth, bounds.Height));
			}
		}


		static void DrawCollectionsPopup()
		{
			if (activeCollection == null || activeCollection.Chips.Count <= 0) return;

			DrawSettings.UIThemeDLS theme = DrawSettings.ActiveUITheme;
			Project project = Project.ActiveProject;

			int firstButtonIndex = activeCollection.Chips.Count - 1;
			int pressedIndex = -1;
			Vector2 layoutOrigin = collectionPopupBottomLeft + new Vector2(0, 0);
			bool expandLeft = layoutOrigin.x > Seb.SebVis.UI.UI.HalfWidth;
			bool isFirstPartial = true;
			bool openedContextMenu = false;

			while (firstButtonIndex >= 0)
			{
				Bounds2D collectionBounds = default;
				int numButtonsToDraw = 0;

				// Layout pass: calculate draw bounds (stop before going past top of screen)
				using (Seb.SebVis.UI.UI.BeginBoundsScope(draw: false))
				{
					Vector2 buttonLayoutPos = layoutOrigin;

					for (int i = firstButtonIndex; i >= 0; i--)
					{
						string chipName = activeCollection.Chips[i];
						Seb.SebVis.UI.UI.Button(chipName, DrawSettings.ActiveUITheme.ChipButton, buttonLayoutPos, new Vector2(0, buttonHeight), false, true, false, Anchor.BottomLeft);
						buttonLayoutPos = Seb.SebVis.UI.UI.PrevBounds.TopLeft + Vector2.up * buttonSpacing;

						// Stop if approaching top of screen (we'll draw the rest of the collection starting on a new line)
						if (buttonLayoutPos.y > Seb.SebVis.UI.UI.Height - 0.1f) break;

						collectionBounds = Seb.SebVis.UI.UI.GetCurrentBoundsScope();
						numButtonsToDraw++;
					}
				}

				if (expandLeft && !isFirstPartial)
				{
					collectionBounds = Bounds2D.Translate(collectionBounds, Vector2.left * collectionBounds.Width);
				}

				// Draw the collections (or as much as fit vertically), as well as a background panel
				Bounds2D panelBounds = Bounds2D.Grow(collectionBounds, buttonSpacing * 2);
				panelBounds = new Bounds2D(new Vector2(panelBounds.Min.x, Height), panelBounds.Max);
				Seb.SebVis.UI.UI.DrawPanel(panelBounds, theme.StarredBarCol);
				int buttonIndex = DrawCollectionsPopupPartial(collectionBounds.BottomLeft, collectionBounds.Width, firstButtonIndex, numButtonsToDraw, ref openedContextMenu);
				if (buttonIndex != -1) pressedIndex = buttonIndex;

				// Prepare for next part of the collection (if not all did fit on the screen)
				firstButtonIndex -= numButtonsToDraw;
				layoutOrigin = expandLeft ? panelBounds.BottomLeft : panelBounds.BottomRight;
				isFirstPartial = false;
			}

			if (!openedContextMenu)
			{
				if (pressedIndex != -1)
				{
					project.controller.StartPlacing(project.chipLibrary.GetChipDescription(activeCollection.Chips[pressedIndex]));
					if (KeyboardShortcuts.MultiModeHeld)
					{
						closeActiveCollectionMultiModeExit = true;
					}
					else
					{
						activeCollection = null;
					}
				}
				else if (KeyboardShortcuts.CancelShortcutTriggered || (InputHelper.IsAnyMouseButtonDownThisFrame_IgnoreConsumed() && Time.frameCount != collectionInteractFrame) || UIDrawer.ActiveMenu != UIDrawer.MenuType.None)
				{
					activeCollection = null;
				}
			}
		}

		static int DrawCollectionsPopupPartial(Vector2 bottomLeftCurr, float maxWidth, int startIndex, int count, ref bool openedContextMenu)
		{
			int pressedIndex = -1;
			int endIndex = startIndex - count + 1;
			ButtonTheme theme = DrawSettings.ActiveUITheme.ChipButton;
			DevChipInstance viewedChip = Project.ActiveProject.ViewedChip;
			bool ignoreInputs = ContextMenu.HasFocus();

			// Draw pop-up buttons
			for (int i = startIndex; i >= endIndex; i--)
			{
				const float offsetX = 0.55f;
				string chipName = activeCollection.Chips[i];
				bool enabled = viewedChip.CanAddSubchip(chipName);
				if (Seb.SebVis.UI.UI.Button(chipName, theme, bottomLeftCurr, new Vector2(maxWidth, buttonHeight), enabled, false, false, Anchor.BottomLeft, true, offsetX, ignoreInputs))
				{
					pressedIndex = i;
				}
				else if (InputHelper.IsMouseDownThisFrame(MouseButton.Right) && Seb.SebVis.UI.UI.MouseInsideBounds(Seb.SebVis.UI.UI.PrevBounds))
				{
					ContextMenu.OpenBottomBarContextMenu(chipName, false, true);
					openedContextMenu = true;
				}
				else if (!ignoreInputs && Seb.SebVis.UI.UI.MouseInsideBounds(Seb.SebVis.UI.UI.PrevBounds))
				{
					// Display to the side, so that the other chips in the collection aren't covered
					bool showOnLeft = Seb.SebVis.UI.UI.PrevBounds.Centre.x > Seb.SebVis.UI.UI.HalfWidth;
					Vector2 tooltipPos = showOnLeft ? Seb.SebVis.UI.UI.PrevBounds.CentreLeft + Vector2.left * (buttonSpacing + tooltipSpacing) : Seb.SebVis.UI.UI.PrevBounds.CentreRight + Vector2.right * (buttonSpacing + tooltipSpacing);
					ChipTooltipUI.Show(chipName, tooltipPos, showOnLeft ? Anchor.CentreRight : Anchor.CentreLeft);
				}

				bottomLeftCurr = Seb.SebVis.UI.UI.PrevBounds.TopLeft + Vector2.up * buttonSpacing;
			}

			return pressedIndex;
		}


		static bool MouseIsOverBar() => InputHelper.MouseInBounds_ScreenSpace(barBounds_ScreenSpace);

		static void ExitToMainMenu()
		{
			// (no need to warn about changes included in the saved state, since that can be loaded from the main menu)
			Project project = Project.ActiveProject;
			if (project.ActiveChipHasUnsavedChanges() && !project.WorkStateIsUpToDate()) UnsavedChangesPopup.OpenPopup(ExitIfTrue);
			else ExitIfTrue(true);

			static void ExitIfTrue(bool exit)
			{
				if (exit)
				{
					Project.ActiveProject.NotifyExit();
					UIDrawer.SetActiveMenu(UIDrawer.MenuType.MainMenu);
				}
			}
		}

		static void SaveState()
		{
			Project.ActiveProject.SaveWorkState();
			UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
		}

		static void ToggleSidebar()
		{
			Project.ActiveProject.ToggleStarredChipsLocation();
			Project.ActiveProject.SaveCurrentProjectDescription();
			UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
		}

		static void OpenSaveMenu() => UIDrawer.SetActiveMenu(UIDrawer.MenuType.ChipSave);
		static void OpenSearchMenu() => UIDrawer.SetActiveMenu(UIDrawer.MenuType.Search);
		static void OpenLibraryMenu() => UIDrawer.SetActiveMenu(UIDrawer.MenuType.ChipLibrary);
		static void OpenPreferencesMenu() => UIDrawer.SetActiveMenu(UIDrawer.MenuType.Preferences);

		static void CreateNewChip()
		{
			if (Project.ActiveProject.ActiveChipHasUnsavedChanges()) UnsavedChangesPopup.OpenPopup(ConfirmNewChip);
			else ConfirmNewChip(true);

			static void ConfirmNewChip(bool confirm)
			{
				if (confirm)
				{
					Project.ActiveProject.CreateBlankDevChip();
				}
			}
		}

		static void HandleKeyboardShortcuts()
		{
			if (MenuButtonsAndShortcutsEnabled)
			{
				if (KeyboardShortcuts.CreateNewChipShortcutTriggered) CreateNewChip();
				if (KeyboardShortcuts.SaveChipShortcutTriggered) OpenSaveMenu();
				if (KeyboardShortcuts.LibraryShortcutTriggered) OpenLibraryMenu();
			}

			if (KeyboardShortcuts.SaveStateShortcutTriggered) SaveState();
			if (KeyboardShortcuts.PreferencesShortcutTriggered) OpenPreferencesMenu();
			if (KeyboardShortcuts.QuitToMainMenuShortcutTriggered) ExitToMainMenu();
		}

		public static void Reset()
		{
			scrollX = 0;
			chipBarTotalWidthLastFrame = 0;
			chipBarOverflows = false;
			CancelInteraction();
		}

		static void CancelInteraction()
		{
			isDraggingScrollbar = false;
			isDraggingChipBar = false;
			activeCollection = null;
		}
	}
}