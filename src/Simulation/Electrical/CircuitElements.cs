using System;
using System.Collections.Generic;
using DLS.Description;

namespace DLS.Simulation.Electrical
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

	public sealed class Transistor(SimChip chip, Net b, Net c, Net e)
	{
		// Number of consecutive steps for which the limiting values can be exceeded before the transistor gets damaged
		// (so that it isn't affected by voltages which are still in the process of settling)
		const int maxOverloadedSteps = 20;

		// Below this voltage, the base no longer counts as being powered (it's not enough for the transistor to conduct)
		const double minPoweredBaseVoltage = 0.5;

		public readonly Net Base = b;
		public readonly Net Collector = c;
		public readonly Net Emitter = e;
		public int InternalEmitterIndex; // index inside of the block

		// Junction voltages
		public double Vbe, Vbc;
		public double IterationVbe, IterationVbc;

		uint exceededLimits; // see BC547Chip for the flags
		int numOverloadedSteps;

		// Resistance between emitter and ground, if the emitter is currently being pulled high by the base alone (otherwise zero)
		double leakLoadResistance;
		int numLeakingSteps;

		public bool IsDamaged => chip.InternalState[BC547Chip.DamagedIndex] != 0;

		public void SetReadings(double vb, double vc, double ve, double ib, double ic)
		{
			ElectricalState.Store(chip.InternalState, BC547Chip.VoltagesIndex, vb, vc, ve);
			ElectricalState.Store(chip.InternalState, BC547Chip.CurrentsIndex, ib, ic);

			UpdateLeak(ve, ib, ic);

			exceededLimits = 0;
			if (Math.Abs(ic) > BC547Model.MaxCollectorCurrent) exceededLimits |= BC547Chip.CollectorCurrentExceeded;
			if (Math.Abs(ib) > BC547Model.MaxBaseCurrent) exceededLimits |= BC547Chip.BaseCurrentExceeded;
			if (BC547Model.Power(vb - ve, vc - ve, ib, ic) > BC547Model.MaxPower) exceededLimits |= BC547Chip.PowerExceeded;
		}

		// The base-emitter junction is a diode, so a signal at the base also reaches the emitter when the collector isn't supplying any current
		// (such as in an AND gate, if the other transistor is off). The base resistor must be large enough, compared to the resistor at
		// the emitter, for this to be seen as low.
		void UpdateLeak(double ve, double ib, double ic)
		{
			const double minCurrent = 1e-6;
			double ie = ib + ic;
			bool isSuppliedByBase = ib > minCurrent && ic <= ib && ie >= ib / 2;
			bool isLeaking = isSuppliedByBase && !Emitter.IsRail && ve >= Net.LogicThreshold;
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

		// Returns true if the transistor has just been damaged
		public bool UpdateOverload()
		{
			numOverloadedSteps = exceededLimits != 0 ? numOverloadedSteps + 1 : 0;
			if (numOverloadedSteps <= maxOverloadedSteps || IsDamaged) return false;

			uint[] state = chip.InternalState;
			double ve = ElectricalState.Read(state, BC547Chip.VoltagesIndex + 2);
			double vbe = ElectricalState.Read(state, BC547Chip.VoltagesIndex) - ve;
			double vce = ElectricalState.Read(state, BC547Chip.VoltagesIndex + 1) - ve;
			ElectricalState.Store(state, BC547Chip.DamageVoltagesIndex, vbe, vce);
			Array.Copy(state, BC547Chip.CurrentsIndex, state, BC547Chip.DamageCurrentsIndex, 2);

			state[BC547Chip.DamagedIndex] = exceededLimits;
			exceededLimits = 0;
			return true;
		}

		// Damage is reset once the base is no longer being powered. Returns true if this has just happened
		public bool TryResetDamage()
		{
			if (!IsDamaged || Base.Voltage >= minPoweredBaseVoltage) return false;

			Repair();
			return true;
		}

		public void Repair()
		{
			chip.InternalState[BC547Chip.DamagedIndex] = 0;
			exceededLimits = 0;
			numOverloadedSteps = 0;
		}
	}

	// Voltages and currents are stored in the internal state of the chips, so that they can be displayed, and so that the state of
	// the circuit isn't lost if it is modified, or saved and restored.
	public static class ElectricalState
	{
		public static bool IsElectricalType(ChipType type) => type is ChipType.BC547 or ChipType.Resistor;

		public static float Read(uint[] internalState, int index) => BitConverter.UInt32BitsToSingle(internalState[index]);

		public static void Store(uint[] internalState, int startIndex, params ReadOnlySpan<double> values)
		{
			for (int i = 0; i < values.Length; i++) internalState[startIndex + i] = BitConverter.SingleToUInt32Bits((float)values[i]);
		}
	}
}
