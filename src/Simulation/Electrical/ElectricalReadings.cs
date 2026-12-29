using System;
using System.Collections.Generic;
using System.Globalization;
using DigitalLogicSimEvoMod.Description.Helpers;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Simulation.BuiltinChips;

namespace DigitalLogicSimEvoMod.Simulation.Electrical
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

			if (chip.ChipType == ChipType.Resistor)
			{
				float voltage = Math.Abs(ElectricalState.Read(state, ResistorChip.VoltagesIndex) - ElectricalState.Read(state, ResistorChip.VoltagesIndex + 1));
				float current = voltage / Math.Max(1, state[ResistorChip.ResistanceIndex]);
				return [$"{FormatVoltage(voltage)}  {FormatCurrent(current)}"];
			}

			if (ChipTypeHelper.IsElectricalLedType(chip.ChipType)) return GetLedReadings(state);

			if (state[BC547Chip.DamagedIndex] != 0) return GetDamageText(state);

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

		static string[] GetLedReadings(uint[] state)
		{
			uint cause = state[LedChip.DamagedIndex];
			if (cause == 0)
			{
				float voltage = ElectricalState.Read(state, LedChip.VoltagesIndex) - ElectricalState.Read(state, LedChip.VoltagesIndex + 1);
				return [$"{FormatVoltage(voltage)}  {FormatCurrent(ElectricalState.Read(state, LedChip.CurrentIndex))}"];
			}

			float damageVoltage = ElectricalState.Read(state, LedChip.DamageVoltageIndex);
			float damageCurrent = ElectricalState.Read(state, LedChip.DamageCurrentIndex);

			List<string> lines = [];
			if ((cause & LedChip.CurrentExceeded) != 0) lines.Add(FormatExceededLimit("CURRENT", "I", damageCurrent, LedModel.MaxCurrent, "A"));
			if ((cause & LedChip.PowerExceeded) != 0) lines.Add(FormatExceededLimit("POWER", "P", damageVoltage * damageCurrent, LedModel.MaxPower, "W"));
			lines.Add($"When damaged: {FormatVoltage(damageVoltage)}  {FormatAmps(damageCurrent)}");
			lines.Add("Connect a resistor in series (e.g. 330)");
			lines.Add("Resets when no longer powered");
			return [.. lines];
		}

		// Describes which of the limiting values have been exceeded, along with the voltages and currents at that moment
		static string[] GetDamageText(uint[] state)
		{
			const string resetText = "Resets when the base is no longer powered";
			uint cause = state[BC547Chip.DamagedIndex];
			float vbe = ElectricalState.Read(state, BC547Chip.DamageVoltagesIndex);
			float vce = ElectricalState.Read(state, BC547Chip.DamageVoltagesIndex + 1);
			float ib = ElectricalState.Read(state, BC547Chip.DamageCurrentsIndex);
			float ic = ElectricalState.Read(state, BC547Chip.DamageCurrentsIndex + 1);

			List<string> lines = [];
			AddIfExceeded(BC547Chip.CollectorCurrentExceeded, "COLLECTOR CURRENT", "IC", Math.Abs(ic), BC547Model.MaxCollectorCurrent, "A");
			AddIfExceeded(BC547Chip.BaseCurrentExceeded, "BASE CURRENT", "IB", Math.Abs(ib), BC547Model.MaxBaseCurrent, "A");
			AddIfExceeded(BC547Chip.PowerExceeded, "POWER", "P", BC547Model.Power(vbe, vce, ib, ic), BC547Model.MaxPower, "W");
			if (lines.Count == 0) return ["DAMAGED", resetText];

			lines.Add($"When damaged: VCE {FormatVoltage(vce)}  VBE {FormatVoltage(vbe)}  IC {FormatAmps(ic)}  IB {FormatAmps(ib)}");
			lines.Add(resetText);
			return [.. lines];

			void AddIfExceeded(uint flag, string name, string symbol, double value, double max, string unit)
			{
				if ((cause & flag) != 0) lines.Add(FormatExceededLimit(name, symbol, value, max, unit));
			}
		}

		static string FormatExceededLimit(string name, string symbol, double value, double max, string unit) =>
			$"DAMAGED: MAX. {name} EXCEEDED: {symbol} = {Format((float)value, "0.000")} [{unit}] (max. {Format((float)max, "0.0#")} [{unit}])";

		static string FormatAmps(float amps) => Format(amps, "0.000") + " [A]";

		static string FormatVoltage(float volts) => Format(volts, "0.00") + " [V]";

		static string FormatCurrent(float amps) => Math.Abs(amps) < 1e-3f ? Format(amps * 1e6f, "0.0") + " [uA]" : Format(amps * 1e3f, "0.00") + " [mA]";

		static string Format(float value, string format)
		{
			string text = value.ToString(format, CultureInfo.InvariantCulture);
			return text.Trim('-', '0', '.').Length == 0 ? text.TrimStart('-') : text; // avoid negative zero
		}
	}
}
