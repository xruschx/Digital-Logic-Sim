using System;
using System.Globalization;

namespace DLS.Simulation.Electrical
{
	// Text describing the voltages and currents of an electrical component
	public static class ElectricalReadings
	{
		const string missingBaseResistorText = "NO BASE RESISTOR: connect one (e.g. 10k) between the signal and B";

		public static string[] GetText(SimChip chip)
		{
			string[] readings = GetReadings(chip);
			if (chip.IsMissingBaseResistor) return [missingBaseResistorText, .. readings];
			if (chip.SuggestedBaseResistance == 0) return readings;

			string suggestion = ElectricalUnits.FormatResistance(chip.SuggestedBaseResistance);
			return [$"BASE RESISTOR TOO SMALL: signal passes from B to E. Use {suggestion} or more", .. readings];
		}

		static string[] GetReadings(SimChip chip)
		{
			uint[] state = chip.InternalState;

			if (chip.ChipType == Description.ChipType.Resistor)
			{
				float voltage = Math.Abs(ElectricalState.Read(state, ResistorChip.VoltagesIndex) - ElectricalState.Read(state, ResistorChip.VoltagesIndex + 1));
				float current = voltage / Math.Max(1, state[ResistorChip.ResistanceIndex]);
				return [$"{FormatVoltage(voltage)}  {FormatCurrent(current)}"];
			}

			if (state[BC547Chip.DamagedIndex] != 0)
			{
				return ["DAMAGED: exceeded max. IC (100 mA), IB (200 mA) or power (500 mW)", "Edit the circuit to replace the transistor"];
			}

			float vb = ElectricalState.Read(state, BC547Chip.VoltagesIndex);
			float vc = ElectricalState.Read(state, BC547Chip.VoltagesIndex + 1);
			float ve = ElectricalState.Read(state, BC547Chip.VoltagesIndex + 2);
			float ib = ElectricalState.Read(state, BC547Chip.CurrentsIndex);
			float ic = ElectricalState.Read(state, BC547Chip.CurrentsIndex + 1);

			return
			[
				$"VBE {FormatVoltage(vb - ve)}  VCE {FormatVoltage(vc - ve)}",
				$"IB {FormatCurrent(ib)}  IC {FormatCurrent(ic)}"
			];
		}

		static string FormatVoltage(float volts) => Format(volts, "0.00") + " V";

		static string FormatCurrent(float amps) => Math.Abs(amps) < 1e-3f ? Format(amps * 1e6f, "0.0") + " uA" : Format(amps * 1e3f, "0.00") + " mA";

		static string Format(float value, string format)
		{
			string text = value.ToString(format, CultureInfo.InvariantCulture);
			return text.Trim('-', '0', '.').Length == 0 ? text.TrimStart('-') : text; // avoid negative zero
		}
	}
}
