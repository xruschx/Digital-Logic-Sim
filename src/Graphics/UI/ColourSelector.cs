using System;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Helpers;
using DigitalLogicSimEvoMod.Seb.SebVis;
using DigitalLogicSimEvoMod.Seb.SebVis.UI;

namespace DigitalLogicSimEvoMod.Graphics.UI
{
	// Colour picker, with an input field for the hex code beneath it
	public sealed class ColourSelector(string id)
	{
		static readonly Func<string, bool> hexStringInputValidator = ValidateHexStringInput;

		readonly UIHandle ID_Picker = new(id + "_Picker");
		readonly UIHandle ID_HexInput = new(id + "_HexInput");

		string hexString;

		public Color Colour { get; private set; }
		public bool IsTextInputFocused => Seb.SebVis.UI.UI.GetInputFieldState(ID_HexInput).focused;

		public void SetColour(Color col)
		{
			ColourPickerState picker = Seb.SebVis.UI.UI.GetColourPickerState(ID_Picker);
			picker.hueHandleSelected = false;
			picker.satValHandleSelected = false;
			picker.SetRGB(col);

			Colour = picker.GetRGB();
			UpdateHexStringFromColour();
		}

		// Returns the currently selected colour
		public Color Draw(Vector2 topLeft, float width, float spacing)
		{
			Color pickerCol = Seb.SebVis.UI.UI.DrawColourPicker(ID_Picker, topLeft, width, Anchor.TopLeft);

			InputFieldTheme inputTheme = MenuHelper.Theme.ChipNameInputField;
			inputTheme.fontSize = MenuHelper.Theme.FontSizeRegular;
			Vector2 inputPos = Seb.SebVis.UI.UI.PrevBounds.BottomLeft + Vector2.down * spacing;
			InputFieldState hexInput = Seb.SebVis.UI.UI.InputField(ID_HexInput, inputTheme, inputPos, new Vector2(width, DrawSettings.ButtonHeight), "#", Anchor.TopLeft, 1, hexStringInputValidator);

			if (pickerCol != Colour)
			{
				Colour = pickerCol;
				UpdateHexStringFromColour();
			}
			else if (hexString != hexInput.text)
			{
				UpdateColourFromHexString(hexInput.text);
			}

			return Colour;
		}

		void UpdateHexStringFromColour()
		{
			hexString = string.Concat("#", ColHelper.ToHexCode(Colour).AsSpan(0, 6)); // (without alpha)
			Seb.SebVis.UI.UI.GetInputFieldState(ID_HexInput).SetText(hexString, false);
		}

		void UpdateColourFromHexString(string newHexString)
		{
			hexString = newHexString;

			if (ColHelper.TryParseHexCode(hexString.Replace("#", "").PadRight(6, '0'), out Color col))
			{
				ColourPickerState picker = Seb.SebVis.UI.UI.GetColourPickerState(ID_Picker);
				picker.SetRGB(col);
				Colour = picker.GetRGB();
			}
		}

		static bool ValidateHexStringInput(string text)
		{
			if (string.IsNullOrWhiteSpace(text)) return true;

			int numHexDigits = 0;

			for (int i = 0; i < text.Length; i++)
			{
				if (i == 0 && text[i] == '#') continue;

				if (Uri.IsHexDigit(text[i]))
				{
					numHexDigits++;
				}
				else return false;
			}

			return numHexDigits <= 6;
		}
	}
}
