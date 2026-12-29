using System.Globalization;
using System.Linq;
using DLS.DigitalLogicSimEvoMod;
using DLS.SaveSystem;
using Seb.Engine;
using Seb.Helpers;
using Seb.Vis;
using Seb.Vis.UI;

namespace DLS.Graphics
{
	// Screen of the main menu for choosing which saved state of work to load
	public static class LoadStateScreen
	{
		public enum Result
		{
			None,
			Back,
			Delete
		}

		const int BackButtonIndex = 0;
		const int DeleteButtonIndex = 1;
		const int LoadButtonIndex = 2;

		static readonly UIHandle ID_StatesScrollView = new("MainMenu_StatesScrollView");
		static readonly UI.ScrollViewDrawContentFunc drawStatesFunc = DrawStates;
		static readonly string[] buttonNames = ["BACK", "DELETE", "LOAD"];
		static readonly bool[] buttonStates = new bool[buttonNames.Length];

		static WorkStateInfo[] states = [];
		static string[] descriptions = [];
		static string[] saveTimes = [];
		static int selectedIndex = -1;
		static bool interactable;

		static WorkStateInfo Selected => selectedIndex >= 0 && selectedIndex < states.Length ? states[selectedIndex] : null;

		public static void Open()
		{
			UI.GetScrollbarState(ID_StatesScrollView).scrollY = 0;
			Refresh();
		}

		public static void DeleteSelected()
		{
			if (Selected != null) Saver.DeleteWorkState(Selected.Path);
			Refresh();
		}

		static void Refresh()
		{
			selectedIndex = -1;
			states = Loader.LoadAllWorkStateInfos();
			descriptions = states.Select(s => s.ProjectName + "  >  " + GetChipDisplayName(s)).ToArray();
			saveTimes = states.Select(s => s.SaveTime.ToString("d MMM yyyy  HH:mm", CultureInfo.InvariantCulture)).ToArray();

			static string GetChipDisplayName(WorkStateInfo state) => string.IsNullOrEmpty(state.ChipName) ? "(unnamed chip)" : state.ChipName;
		}

		public static Result Draw(bool canInteract)
		{
			interactable = canInteract;
			DrawSettings.UIThemeDLS theme = DrawSettings.ActiveUITheme;

			Vector2 pos = UI.Centre + new Vector2(0, -2.75f);
			Vector2 size = new(68, 28.5f);
			UI.DrawScrollView(ID_StatesScrollView, pos, size, Anchor.Centre, theme.ScrollTheme, drawStatesFunc);

			buttonStates[BackButtonIndex] = canInteract;
			buttonStates[DeleteButtonIndex] = canInteract && Selected != null;
			buttonStates[LoadButtonIndex] = canInteract && Selected is { Problem: null };

			Vector2 buttonRegionPos = UI.PrevBounds.BottomLeft + Vector2.down * DrawSettings.VerticalButtonSpacing;
			int buttonIndex = UI.HorizontalButtonGroup(buttonNames, buttonStates, theme.MainMenuButtonTheme, buttonRegionPos, UI.PrevBounds.Width, UILayoutHelper.DefaultSpacing, 0, Anchor.TopLeft);

			if (Selected is { Problem: not null })
			{
				Vector2 messagePos = UI.PrevBounds.BottomLeft + Vector2.down * (DrawSettings.DefaultButtonSpacing * 2);
				UI.DrawText(Selected.Problem, theme.FontRegular, theme.FontSizeRegular, messagePos, Anchor.TopLeft, Color.yellow);
			}

			if (states.Length == 0)
			{
				string message = $"There are no saved states yet (press {InputHelper.ShortcutModifierName}+S in a project to save one)";
				UI.DrawText(message, theme.FontRegular, theme.FontSizeRegular, pos, Anchor.Centre, new Color(1, 1, 1, 0.5f));
			}

			if (buttonIndex == LoadButtonIndex) Main.LoadWorkState(Selected);
			return buttonIndex switch
			{
				BackButtonIndex => Result.Back,
				DeleteButtonIndex => Result.Delete,
				_ => Result.None
			};
		}

		static void DrawStates(Vector2 topLeft, float width, bool isLayoutPass)
		{
			const float textPad = 1;
			DrawSettings.UIThemeDLS theme = DrawSettings.ActiveUITheme;

			for (int i = 0; i < states.Length; i++)
			{
				ButtonTheme buttonTheme = i == selectedIndex ? theme.ProjectSelectionButtonSelected : theme.ProjectSelectionButton;
				float alpha = states[i].Problem == null ? 1 : 0.5f;
				buttonTheme.textCols.normal.a = alpha;

				if (UI.Button(descriptions[i], buttonTheme, topLeft, new Vector2(width, 0), interactable, false, true, Anchor.TopLeft, true, textPad))
				{
					selectedIndex = i;
				}

				topLeft = UI.PrevBounds.BottomLeft;
				Vector2 timePos = UI.PrevBounds.CentreRight + Vector2.left * textPad;
				UI.DrawText(saveTimes[i], buttonTheme.font, buttonTheme.fontSize, timePos, Anchor.TextCentreRight, new Color(1, 1, 1, 0.6f * alpha));
			}
		}
	}
}
