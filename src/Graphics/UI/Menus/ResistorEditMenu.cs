using System;
using System.Globalization;
using DLS.DigitalLogicSimEvoMod;
using DLS.Simulation;
using DLS.Simulation.Electrical;
using Seb.Engine;
using Seb.Vis;
using Seb.Vis.UI;

namespace DLS.Graphics
{
	public static class ResistorEditMenu
	{
		const int maxInputLength = 8;
		static SubChipInstance resistor;

		static readonly UIHandle ID_ResistanceInput = new("ResistorEdit_Resistance");
		static readonly Func<string, bool> inputValidator = ValidateInput;

		public static void DrawMenu()
		{
			MenuHelper.DrawBackgroundOverlay();
			Draw.ID panelID = UI.ReservePanel();
			DrawSettings.UIThemeDLS theme = DrawSettings.ActiveUITheme;

			Vector2 pos = UI.Centre + Vector2.up * (UI.HalfHeight * 0.25f);

			using (UI.BeginBoundsScope(true))
			{
				UI.DrawText("Resistance [ohm]", theme.FontBold, theme.FontSizeRegular, pos, Anchor.TextCentre, Color.white * 0.8f);

				InputFieldTheme inputFieldTheme = theme.ChipNameInputField;
				inputFieldTheme.fontSize = theme.FontSizeRegular;

				Vector2 size = new(12, DrawSettings.SelectorWheelHeight);
				Vector2 inputPos = UI.PrevBounds.CentreBottom + Vector2.down * DrawSettings.VerticalButtonSpacing;
				InputFieldState state = UI.InputField(ID_ResistanceInput, inputFieldTheme, inputPos, size, "e.g. 4.7k", Anchor.CentreTop, 1, inputValidator, forceFocus: true);
				bool isValid = ElectricalUnits.TryParseResistance(state.text, out uint resistance);

				MenuHelper.CancelConfirmResult result = MenuHelper.DrawCancelConfirmButtons(UI.GetCurrentBoundsScope().BottomLeft, UI.GetCurrentBoundsScope().Width, true, canConfirm: isValid);
				MenuHelper.DrawReservedMenuPanel(panelID, UI.GetCurrentBoundsScope());

				if (result == MenuHelper.CancelConfirmResult.Cancel)
				{
					UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
				}
				else if (result == MenuHelper.CancelConfirmResult.Confirm && isValid)
				{
					Project.ActiveProject.NotifyResistanceChanged(resistor, resistance);
					UIDrawer.SetActiveMenu(UIDrawer.MenuType.None);
				}
			}
		}

		public static void OnMenuOpened()
		{
			resistor = (SubChipInstance)ContextMenu.interactionContext;
			uint resistance = resistor.InternalData[ResistorChip.ResistanceIndex];
			UI.GetInputFieldState(ID_ResistanceInput).SetText(resistance.ToString(CultureInfo.InvariantCulture));
		}

		// Allow digits, a decimal separator, and k or M at the end
		static bool ValidateInput(string s)
		{
			if (s.Length > maxInputLength) return false;

			int numSeparators = 0;
			for (int i = 0; i < s.Length; i++)
			{
				if (char.IsAsciiDigit(s[i])) continue;
				if (s[i] is '.' or ',' && ++numSeparators == 1) continue;
				if (i > 0 && i == s.Length - 1 && s[i] is ('k' or 'K' or 'm' or 'M')) continue;
				return false;
			}

			return true;
		}
	}
}
