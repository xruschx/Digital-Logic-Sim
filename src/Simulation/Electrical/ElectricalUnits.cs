using System;
using System.Globalization;
using DigitalLogicSimEvoMod.Simulation.BuiltinChips;

namespace DigitalLogicSimEvoMod.Simulation.Electrical
{
	public static class ElectricalUnits
	{
		// Round to two significant digits
		public static uint RoundResistance(double ohms)
		{
			ohms = Math.Clamp(ohms, 1, ResistorChip.MaxResistance);
			double scale = Math.Pow(10, Math.Floor(Math.Log10(ohms)) - 1);
			return (uint)Math.Max(1, Math.Round(Math.Round(ohms / scale) * scale));
		}

		// Display resistance in the shortest possible way without losing precision (e.g. 330, 4.7k, or 1M)
		public static string FormatResistance(uint ohms)
		{
			decimal value = ohms;
			if (ohms >= 1_000_000) return (value / 1_000_000).ToString("0.######", CultureInfo.InvariantCulture) + "M";
			if (ohms >= 1000) return (value / 1000).ToString("0.###", CultureInfo.InvariantCulture) + "k";
			return ohms.ToString(CultureInfo.InvariantCulture);
		}

		// Parse resistance in ohms, optionally with a suffix (e.g. 4700, or 4.7k)
		public static bool TryParseResistance(string text, out uint ohms)
		{
			ohms = 0;
			if (string.IsNullOrEmpty(text)) return false;

			decimal multiplier = char.ToLowerInvariant(text[^1]) switch
			{
				'k' => 1000,
				'm' => 1_000_000,
				_ => 1
			};

			string number = (multiplier == 1 ? text : text[..^1]).Replace(',', '.');
			if (!decimal.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value)) return false;
			if (value > ResistorChip.MaxResistance) return false;

			value = Math.Round(value * multiplier);
			if (value is < 1 or > ResistorChip.MaxResistance) return false;

			ohms = (uint)value;
			return true;
		}
	}
}
