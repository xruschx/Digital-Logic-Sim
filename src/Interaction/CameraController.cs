using System;
using System.Collections.Generic;
using System.Linq;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Interaction.Interfaces;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Graphics;
using DigitalLogicSimEvoMod.Graphics.UI;
using DigitalLogicSimEvoMod.Graphics.UI.Menus;
using DigitalLogicSimEvoMod.Seb.Helpers.Input;
using DigitalLogicSimEvoMod.Seb.SebVis.UI;
using DigitalLogicSimEvoMod.Seb.Types;
using ContextMenu = DigitalLogicSimEvoMod.Graphics.UI.Menus.ContextMenu;

namespace DigitalLogicSimEvoMod.Interaction
{
	public static class CameraController
	{
		public const float StartupOrthoSize = 5;

		static readonly float zoomSpeed = 1f;
		static readonly bool zoomToMouse = true;
		const float keyboardPanSpeed = 1.5f; // in multiples of half the screen height per second (so independent of zoom level)
		const float keyboardZoomSpeed = 1.5f;
		public static readonly Vector2 zoomRange = new(0.2f, 64);
		static Camera camera;
		static bool isMovingCamera;
		static bool isDragZoomingCamera;
		static Vector2 dragZoomMousePrev;

		static Vector2 mouseDragScreenPosOld;

		static ViewState customizeView = new();
		static ViewState mainMenuView = new();
		public static ViewState activeView;
		static Dictionary<string, ViewState> chipViewStateLookup = [];

		static bool CanMove => UIDrawer.ActiveMenu is UIDrawer.MenuType.None or UIDrawer.MenuType.BottomBarMenuPopup or UIDrawer.MenuType.ChipCustomization;
		static bool CanZoom => UIDrawer.ActiveMenu is UIDrawer.MenuType.None or UIDrawer.MenuType.BottomBarMenuPopup or UIDrawer.MenuType.ChipCustomization;
		static bool CanStartNewInput => !InteractionState.MouseIsOverUI;


		public static void Reset()
		{
			chipViewStateLookup = [];
			customizeView = new ViewState();
			mainMenuView = new ViewState();
			activeView = new ViewState();

			camera = Camera.main;

			UpdateCameraState();
			camera.backgroundColor = DrawSettings.ActiveTheme.BackgroundCol;
		}

		public static void Update()
		{
			ViewState newActiveViewState = GetActiveViewState();
			if (activeView != newActiveViewState)
			{
				activeView = newActiveViewState;
			}
			else
			{
				if (KeyboardShortcuts.ResetCameraShortcutTriggered)
				{
					chipViewStateLookup.Remove(Project.ActiveProject.ViewedChip.ChipName);
				}

				Vector2 mouseScreenPos = InputHelper.MousePos;
				Vector2 mouseWorldPos = camera.ScreenToWorldPoint(mouseScreenPos);

				HandlePanInput(mouseScreenPos, mouseWorldPos);
				HandleZoomInput(mouseScreenPos);
				HandleKeyboardInput();
			}

			UpdateCameraState();
		}

		// Pan with middle-mouse drag or alt+left-mouse drag
		static void HandlePanInput(Vector2 mouseScreenPos, Vector2 mouseWorldPos)
		{
			if (CanMove)
			{
				bool altLeftMouseDown = KeyboardShortcuts.CameraActionKeyHeld && InputHelper.IsMouseDownThisFrame(MouseButton.Left);
				bool middleMouseDown = InputHelper.IsMouseDownThisFrame(MouseButton.Middle);

				if ((altLeftMouseDown || middleMouseDown) && !isDragZoomingCamera)
				{
					mouseDragScreenPosOld = mouseScreenPos;
					isMovingCamera = CanStartNewInput;
					ContextMenu.CloseContextMenu();
				}

				if ((InputHelper.IsMouseHeld(MouseButton.Middle) || InputHelper.IsMouseHeld(MouseButton.Left)) && isMovingCamera)
				{
					Vector2 mouseWorldPosOld = camera.ScreenToWorldPoint(mouseDragScreenPosOld);
					MovePosition(mouseWorldPosOld - mouseWorldPos);
					mouseDragScreenPosOld = mouseScreenPos;
				}
			}

			// Release
			if (InputHelper.IsMouseUpThisFrame(MouseButton.Middle) || InputHelper.IsMouseUpThisFrame(MouseButton.Left))
			{
				isMovingCamera = false;
			}
		}

		// Zoom with middle mouse scroll, or alt+right-mouse drag
		static void HandleZoomInput(Vector2 mouseScreenPos)
		{
			if (CanStartNewInput && CanZoom)
			{
				Vector2 mouseWorldPosAfterPanning = camera.ScreenToWorldPoint(mouseScreenPos);
				float zoomPrev = activeView.OrthoSize;
				float targetZoom = zoomPrev;

				if (isDragZoomingCamera)
				{
					Vector2 delta = mouseScreenPos - dragZoomMousePrev;
					dragZoomMousePrev = mouseScreenPos;
					float zoomDeltaRaw = -delta.magnitude * Mathf.Sign(Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? delta.x : -delta.y);
					float zoomDelta = zoomDeltaRaw / Screen.width * zoomSpeed * 5 * zoomPrev;
					targetZoom = zoomPrev + zoomDelta;
				}
				// Middle-mouse scroll zoom
				else if (CanMiddleMouseZoom())
				{
					float deltaZoom = -InputHelper.MouseScrollDelta.y * zoomPrev * zoomSpeed * 0.1f;
					targetZoom = zoomPrev + deltaZoom;
				}

				SetZoom(targetZoom);

				if (zoomPrev != activeView.OrthoSize)
				{
					ContextMenu.CloseContextMenu();

					// Adjust cam pos to centre zoom on mouse
					if (zoomToMouse && CanMove && !isDragZoomingCamera)
					{
						Vector2 mouseWorldPosAfterZoom = camera.ScreenToWorldPoint(mouseScreenPos);
						MovePosition(mouseWorldPosAfterPanning - mouseWorldPosAfterZoom);
					}
				}


				// Alt-left mouse drag zoom
				if (InputHelper.IsMouseDownThisFrame(MouseButton.Right) && KeyboardShortcuts.CameraActionKeyHeld && !isMovingCamera)
				{
					isDragZoomingCamera = true;
					dragZoomMousePrev = mouseScreenPos;
				}
			}

			if (InputHelper.IsMouseUpThisFrame(MouseButton.Right))
			{
				isDragZoomingCamera = false;
			}
		}

		// Pan with arrow keys (or keys chosen in the preferences menu), and zoom with ctrl/cmd + plus/minus.
		// Zoom is centred on the screen, since the mouse could be anywhere.
		static void HandleKeyboardInput()
		{
			float deltaTime = Mathf.Min(Time.deltaTime, 0.1f); // avoid big jumps if a frame takes very long

			// While editing text, the keys are used for typing and moving the cursor
			bool isEditingText = UIDrawer.ActiveMenu == UIDrawer.MenuType.ChipCustomization && ChipCustomizationMenu.IsTextInputFocused;
			Vector2 panDir = KeyboardShortcuts.PanDirectionHeld;

			if (CanMove && !isEditingText && panDir != Vector2.zero)
			{
				ContextMenu.CloseContextMenu();
				MovePosition(panDir.normalized * (activeView.OrthoSize * keyboardPanSpeed * deltaTime));
			}

			int zoomDir = (KeyboardShortcuts.ZoomInShortcutHeld ? 1 : 0) - (KeyboardShortcuts.ZoomOutShortcutHeld ? 1 : 0);

			if (CanZoom && zoomDir != 0)
			{
				ContextMenu.CloseContextMenu();
				SetZoom(activeView.OrthoSize * MathF.Exp(-zoomDir * keyboardZoomSpeed * deltaTime));
			}
		}

		// shift scroll reserved for adjusting spacing when placing multiple elements
		static bool CanMiddleMouseZoom() => !(InputHelper.ShiftIsHeld && Project.ActiveProject.controller.IsPlacingElements) && InputHelper.IsMouseInDigitalLogicSimEvoModWindow();

		static void MovePosition(Vector2 delta)
		{
			activeView.Pos += delta;

			UpdateCameraState();
		}

		static void SetZoom(float zoom)
		{
			activeView.OrthoSize = Math.Clamp(zoom, zoomRange.x, zoomRange.y);

			UpdateCameraState();
		}

		static void UpdateCameraState()
		{
			camera.position = activeView.Pos;
			camera.orthographicSize = activeView.OrthoSize;
		}

		// Region of the world which is currently visible (excluding the parts covered by the bottom bar and sidebar)
		public static Bounds2D GetVisibleWorldBounds()
		{
			Vector2 halfSize = new(activeView.OrthoSize * Camera.aspect, activeView.OrthoSize);
			float worldUnitsPerUIUnit = halfSize.x * 2 / UI.Width;
			Vector2 min = activeView.Pos - halfSize + Vector2.up * (BottomBarUI.Height * worldUnitsPerUIUnit);
			Vector2 max = activeView.Pos + halfSize + Vector2.left * (SidebarUI.Width * worldUnitsPerUIUnit);
			return new Bounds2D(min, max);
		}

		static ViewState GetActiveViewState()
		{
			ViewState activeOld = activeView;
			ViewState activeViewNew;

			if (UIDrawer.ActiveMenu == UIDrawer.MenuType.ChipCustomization)
			{
				if (activeOld != customizeView)
				{
					customizeView = new ViewState();
				}

				activeViewNew = customizeView;
			}
			else if (UIDrawer.ActiveMenu == UIDrawer.MenuType.MainMenu)
			{
				activeViewNew = mainMenuView;
			}
			else
			{
				DevChipInstance viewedChip = Project.ActiveProject.ViewedChip;
				string viewedChipKey = viewedChip.ChipName;

				if (!chipViewStateLookup.TryGetValue(viewedChipKey, out activeViewNew))
				{
					activeViewNew = GetViewForChip(viewedChip);
					chipViewStateLookup.Add(viewedChipKey, activeViewNew);
				}
			}

			return activeViewNew;
		}

		// Calculate view params to fit given chip into screen (or as much as possible within max zoom setting)
		public static ViewState GetViewForChip(DevChipInstance viewedChip)
		{
			Bounds2D bounds = Bounds2D.CreateEmpty();
			foreach (IMoveable element in viewedChip.Elements)
			{
				bounds = Bounds2D.Grow(bounds, element.SelectionBoundingBox);
			}

			foreach (WireInstance wire in viewedChip.Wires)
			{
				float wireWidth = (int)wire.bitCount * DrawSettings.WireThickness;
				for (int i = 1; i < wire.WirePointCount - 1; i++)
				{
					Vector2 a = wire.GetWirePoint(i);
					Vector2 b = wire.GetWirePoint(i + 1);
					Vector2 dir = (b - a).normalized;
					Vector2 perp = new(-dir.y, dir.x);
					bounds = Bounds2D.Grow(bounds, a + perp * wireWidth / 2);
					bounds = Bounds2D.Grow(bounds, a - perp * wireWidth / 2);
				}
			}

			ViewState view = new();
			if (Mathf.Max(bounds.Size.x, bounds.Size.y) < DrawSettings.GridSize) return view;

			// Set cam orthoSize to fit contents of chip on screen (excluding the region blocked by the sidebar, if there is one)
			float sidebarWidthT = SidebarUI.Width / UI.Width;
			view.OrthoSize = Mathf.Max(bounds.Height, bounds.Width / (1 - sidebarWidthT) / Camera.aspect) * 0.5f;
			view.OrthoSize += view.OrthoSize * 0.1f; // Padding
			view.OrthoSize = Mathf.Clamp(view.OrthoSize, zoomRange.x, zoomRange.y);

			// Move cam down slightly from bounds centre to account for bottom region of screen blocked by chip bar
			float uiScreenHeight = UI.Width / Camera.aspect;
			float bottomBarWorldHeight = BottomBarUI.Height / uiScreenHeight * view.OrthoSize * 2;
			float sidebarWorldWidth = sidebarWidthT * view.OrthoSize * 2 * Camera.aspect;
			view.Pos = bounds.Centre + Vector2.down * bottomBarWorldHeight / 2 + Vector2.right * sidebarWorldWidth / 2;
			return view;
		}

		public static WorkState.ChipView[] GetChipViews()
		{
			return chipViewStateLookup.Select(v => new WorkState.ChipView { ChipName = v.Key, Position = v.Value.Pos, OrthoSize = v.Value.OrthoSize }).ToArray();
		}

		public static void SetChipViews(WorkState.ChipView[] views)
		{
			chipViewStateLookup = views.ToDictionary(v => v.ChipName, v => new ViewState { Pos = v.Position, OrthoSize = Mathf.Clamp(v.OrthoSize, zoomRange.x, zoomRange.y) });
		}

		public static void NotifyChipNameChanged(string nameNew)
		{
			chipViewStateLookup[nameNew] = activeView;
		}

		public class ViewState
		{
			public float OrthoSize = StartupOrthoSize;
			public Vector2 Pos = Vector2.zero;
		}
	}
}