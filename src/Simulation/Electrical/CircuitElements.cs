using System;
using System.Collections.Generic;
using DigitalLogicSimEvoMod.Description;
using DigitalLogicSimEvoMod.Description.Helpers;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Simulation.BuiltinChips;

namespace DigitalLogicSimEvoMod.Simulation.Electrical
{
	// Set of pins which are all connected together, and so have the same voltage
	public sealed class Net
	{
		public const double SupplyVoltage = 5;

		// Voltage at which digital chips switch between low and high. (TTL levels: at most 0.8 V is low, and at least 2 V is high)
		public const double LogicThreshold = 1.4;

		// Output resistance of digital chips. (Only for nets which are not always driven; otherwise they're treated as ideal)
		const double driverResistance = 25;

		public readonly List<SimPin> Drivers = []; // digital outputs
		public readonly List<SimPin> SolvedPins = []; // pins which get their state from this net

		// The voltage of a rail is dictated by the digital outputs connected to it, and so doesn't have to be calculated
		public bool IsRail;
		public bool ConnectsToBase;
		public CircuitBlock Block;
		public int LocalIndex = -1; // index inside of the block

		public double Voltage;
		public double DriveConductance;
		public double DriveVoltage;
		uint state;

		// Update from the digital outputs. Returns false if this is supposed to be a rail, but none of the outputs are active
		public bool UpdateDrivers()
		{
			bool isDriven = false;
			bool isHigh = true;

			foreach (SimPin driver in Drivers)
			{
				// (input pins controlled by the player are only disconnected until they've received their first state)
				bool isDisconnected = PinState.GetBitTristatedValue(driver.State, 0) >= PinState.LogicDisconnected;
				if (isDisconnected && !driver.isInput) continue;
				isDriven = true;
				isHigh &= driver.FirstBitHigh; // low wins if there's a conflict
			}

			double voltage = isDriven && isHigh ? SupplyVoltage : 0;

			if (IsRail)
			{
				if (!isDriven) return false;
				Voltage = voltage;
				SetState(false);
				return true;
			}

			double conductance = isDriven ? 1 / driverResistance : 0;
			if (conductance != DriveConductance || voltage != DriveVoltage)
			{
				DriveConductance = conductance;
				DriveVoltage = voltage;
				Block.RequestUpdate();
			}

			return true;
		}

		public void SetState(bool isFloating)
		{
			if (isFloating) PinState.SetAllDisconnected(ref state);
			else state = Voltage >= LogicThreshold ? PinState.LogicHigh : PinState.LogicLow;
		}

		public void ApplyStateToPins()
		{
			foreach (SimPin pin in SolvedPins)
			{
				pin.SolvedState = state;
				if (!pin.IsElectricalDriver) pin.State = state;
			}
		}
	}

	public sealed class Resistor(SimChip chip, Net a, Net b)
	{
		public readonly Net NetA = a;
		public readonly Net NetB = b;
		uint ohms;

		public double Conductance { get; private set; }

		// Returns true if the resistance has been changed by the player
		public bool UpdateResistance()
		{
			uint current = Math.Max(1, chip.InternalState[ResistorChip.ResistanceIndex]);
			if (ohms == current) return false;

			ohms = current;
			Conductance = 1.0 / ohms;
			return true;
		}

		public void StoreReadings() => ElectricalState.Store(chip.InternalState, ResistorChip.VoltagesIndex, NetA.Voltage, NetB.Voltage);
	}

	// Component which gets damaged if its limiting values are exceeded
	public abstract class DamageableElement(SimChip chip, int damagedIndex)
	{
		// Number of consecutive steps for which the limiting values can be exceeded before the component gets damaged
		// (so that it isn't affected by voltages which are still in the process of settling)
		protected const int maxOverloadedSteps = 20;

		protected readonly SimChip chip = chip;
		public CircuitBlock Block;

		uint exceededLimits; // see BC547Chip and LedChip for the flags
		int numOverloadedSteps;

		public bool IsDamaged => chip.InternalState[damagedIndex] != 0;

		protected abstract bool IsPowered { get; }

		// Remember the voltages and currents at the moment of being damaged
		protected abstract void StoreDamageReadings(uint[] state);

		protected void SetExceededLimits(uint limits) => exceededLimits = limits;

		// Damage component if it has been overloaded for too long, and reset the damage once it's no longer being powered
		public void UpdateDamage()
		{
			if (IsDamaged)
			{
				if (!IsPowered) Repair();
				return;
			}

			numOverloadedSteps = exceededLimits != 0 ? numOverloadedSteps + 1 : 0;
			if (numOverloadedSteps <= maxOverloadedSteps) return;

			StoreDamageReadings(chip.InternalState);
			chip.InternalState[damagedIndex] = exceededLimits;
			exceededLimits = 0;
			Block.RequestUpdate();
		}

		public void Repair()
		{
			if (!IsDamaged) return;

			chip.InternalState[damagedIndex] = 0;
			exceededLimits = 0;
			numOverloadedSteps = 0;
			Block.RequestUpdate();
		}
	}

	public sealed class Transistor(SimChip chip, Net b, Net c, Net e) : DamageableElement(chip, BC547Chip.DamagedIndex)
	{
		// Below this voltage, the base no longer counts as being powered (it's not enough for the transistor to conduct)
		const double minPoweredBaseVoltage = 0.5;

		public readonly Net Base = b;
		public readonly Net Collector = c;
		public readonly Net Emitter = e;
		public int InternalEmitterIndex; // index inside of the block

		// Junction voltages
		public double Vbe, Vbc;
		public double IterationVbe, IterationVbc;

		// Resistance between emitter and ground, if the emitter is currently being pulled high by the base alone (otherwise zero)
		double leakLoadResistance;
		int numLeakingSteps;
		public bool HasLedInBlock;

		// Damage is reset once the base is no longer being powered
		protected override bool IsPowered => Base.Voltage >= minPoweredBaseVoltage;

		public void SetReadings(double vb, double vc, double ve, double ib, double ic)
		{
			ElectricalState.Store(chip.InternalState, BC547Chip.VoltagesIndex, vb, vc, ve);
			ElectricalState.Store(chip.InternalState, BC547Chip.CurrentsIndex, ib, ic);

			UpdateLeak(ve, ib, ic);

			uint exceededLimits = 0;
			if (Math.Abs(ic) > BC547Model.MaxCollectorCurrent) exceededLimits |= BC547Chip.CollectorCurrentExceeded;
			if (Math.Abs(ib) > BC547Model.MaxBaseCurrent) exceededLimits |= BC547Chip.BaseCurrentExceeded;
			if (BC547Model.Power(vb - ve, vc - ve, ib, ic) > BC547Model.MaxPower) exceededLimits |= BC547Chip.PowerExceeded;
			SetExceededLimits(exceededLimits);
		}

		// The base-emitter junction is a diode, so a signal at the base also reaches the emitter when the collector isn't supplying any current
		// (such as in an AND gate, if the other transistor is off). The base resistor must be large enough, compared to the resistor at
		// the emitter, for this to be seen as low. (Doesn't apply to LEDs, whose voltage hardly depends on the current)
		void UpdateLeak(double ve, double ib, double ic)
		{
			const double minCurrent = 1e-6;
			double ie = ib + ic;
			bool isSuppliedByBase = ib > minCurrent && ic <= ib && ie >= ib / 2;
			bool isLeaking = isSuppliedByBase && !HasLedInBlock && !Emitter.IsRail && ve >= Net.LogicThreshold;
			leakLoadResistance = isLeaking ? ve / ie : 0;
		}

		// Once a problem has been found, the warning stays until the circuit is modified (so it doesn't come and go with the inputs)
		public void UpdateBaseResistorWarning()
		{
			numLeakingSteps = leakLoadResistance > 0 ? numLeakingSteps + 1 : 0;
			if (numLeakingSteps <= maxOverloadedSteps || chip.SuggestedBaseResistance != 0) return;

			// If the collector isn't connected to anything, then the transistor is being used as a diode
			SimPin collectorPin = chip.OutputPins[0];
			if (collectorPin.numInputConnections == 0 && collectorPin.ConnectedTargetPins.Length == 0) return;

			chip.SuggestedBaseResistance = ElectricalUnits.RoundResistance(leakLoadResistance * 10);
		}

		public void ResetBaseResistorWarning()
		{
			chip.SuggestedBaseResistance = 0;
			numLeakingSteps = 0;
		}

		protected override void StoreDamageReadings(uint[] state)
		{
			double ve = ElectricalState.Read(state, BC547Chip.VoltagesIndex + 2);
			double vbe = ElectricalState.Read(state, BC547Chip.VoltagesIndex) - ve;
			double vce = ElectricalState.Read(state, BC547Chip.VoltagesIndex + 1) - ve;
			ElectricalState.Store(state, BC547Chip.DamageVoltagesIndex, vbe, vce);
			Array.Copy(state, BC547Chip.CurrentsIndex, state, BC547Chip.DamageCurrentsIndex, 2);
		}
	}

	public sealed class Led(SimChip chip, Net anode, Net cathode) : DamageableElement(chip, LedChip.DamagedIndex)
	{
		// Below this voltage, a damaged LED no longer counts as being powered (it's not enough for any LED to light up)
		const double minPoweredVoltage = 0.5;

		public readonly Net Anode = anode;
		public readonly Net Cathode = cathode;
		readonly LedModel model = ((LedChip)chip.BuiltinChip).Model;

		protected override bool IsPowered => Anode.Voltage - Cathode.Voltage >= minPoweredVoltage;

		// Current from anode to cathode, along with its derivative with respect to the voltage
		public (double current, double conductance) Evaluate(double voltage) =>
			IsDamaged ? (voltage * LedModel.DamagedConductance, LedModel.DamagedConductance) : model.Evaluate(voltage);

		public void SetReadings(double anodeVoltage, double cathodeVoltage)
		{
			double voltage = anodeVoltage - cathodeVoltage;
			double current = Evaluate(voltage).current;
			ElectricalState.Store(chip.InternalState, LedChip.VoltagesIndex, anodeVoltage, cathodeVoltage, current);

			uint exceededLimits = 0;
			if (current > LedModel.MaxCurrent) exceededLimits |= LedChip.CurrentExceeded;
			if (current * voltage > LedModel.MaxPower) exceededLimits |= LedChip.PowerExceeded;
			SetExceededLimits(exceededLimits);
		}

		protected override void StoreDamageReadings(uint[] state)
		{
			double voltage = ElectricalState.Read(state, LedChip.VoltagesIndex) - ElectricalState.Read(state, LedChip.VoltagesIndex + 1);
			ElectricalState.Store(state, LedChip.DamageVoltageIndex, voltage);
			state[LedChip.DamageCurrentIndex] = state[LedChip.CurrentIndex];
		}
	}

	// Voltages and currents are stored in the internal state of the chips, so that they can be displayed, and so that the state of
	// the circuit isn't lost if it is modified, or saved and restored.
	public static class ElectricalState
	{
		public static bool IsElectricalType(ChipType type) => type is ChipType.BC547 or ChipType.Resistor || ChipTypeHelper.IsElectricalLedType(type);

		public static bool IsDamaged(SimChip chip)
		{
			if (chip.ChipType == ChipType.BC547) return chip.InternalState[BC547Chip.DamagedIndex] != 0;
			return ChipTypeHelper.IsElectricalLedType(chip.ChipType) && chip.InternalState[LedChip.DamagedIndex] != 0;
		}

		// Brightness of an LED (between 0 and 1), as perceived by the eye
		public static float GetLedBrightness(SimChip chip)
		{
			float t = Read(chip.InternalState, LedChip.CurrentIndex) / (float)LedModel.TestCurrent;
			return MathF.Sqrt(Math.Clamp(t, 0, 1));
		}

		public static float Read(uint[] internalState, int index) => BitConverter.UInt32BitsToSingle(internalState[index]);

		public static void Store(uint[] internalState, int startIndex, params ReadOnlySpan<double> values)
		{
			for (int i = 0; i < values.Length; i++) internalState[startIndex + i] = BitConverter.SingleToUInt32Bits((float)values[i]);
		}
	}
}
