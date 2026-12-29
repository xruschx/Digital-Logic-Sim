using DLS.DigitalLogicSimEvoMod.Interaction;
using DLS.DigitalLogicSimEvoMod.Project;
using DLS.Engine;
using DLS.Graphics.UI;
using DLS.Seb.SebVis;

namespace DLS.Graphics.World
{
	public static class WorldDrawer
	{
		public static void DrawWorld()
		{
			Draw.StartLayer(Vector2.zero, 1, false);


			if (UIDrawer.ActiveMenu is UIDrawer.MenuType.ChipCustomization)
			{
				CustomizationSceneDrawer.DrawCustomizationScene();
			}
			else
			{
				DevSceneDrawer.DrawActiveScene();
			}
		}

		public static void DrawGridIfActive(Color col)
		{
			bool isSnapping = KeyboardShortcuts.SnapModeHeld && Project.ActiveProject.controller.IsPlacingOrMovingElementOrCreatingWire;

			if (Project.ActiveProject.ShowGrid || isSnapping)
			{
				DevSceneDrawer.DrawGrid(col);
			}
		}

		public static void Reset()
		{
			CustomizationSceneDrawer.Reset();
		}
	}
}