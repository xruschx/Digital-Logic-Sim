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

		public readonly Net Base = b;
		public readonly Net Collector = c;
		public readonly Net Emitter = e;
		public int InternalEmitterIndex; // index inside of the block

		// Junction voltages
		public double Vbe, Vbc;
		public double IterationVbe, IterationVbc;

		bool isOverloaded;
		int numOverloadedSteps;

		public bool IsDamaged => chip.InternalState[BC547Chip.DamagedIndex] != 0;

		public void SetReadings(double vb, double vc, double ve, double ib, double ic)
		{
			ElectricalState.Store(chip.InternalState, BC547Chip.VoltagesIndex, vb, vc, ve);
			ElectricalState.Store(chip.InternalState, BC547Chip.CurrentsIndex, ib, ic);

			double power = ib * (vb - ve) + ic * (vc - ve);
			isOverloaded = Math.Abs(ic) > BC547Model.MaxCollectorCurrent || Math.Abs(ib) > BC547Model.MaxBaseCurrent || power > BC547Model.MaxPower;
		}

		// Returns true if the transistor has just been damaged
		public bool UpdateOverload()
		{
			numOverloadedSteps = isOverloaded ? numOverloadedSteps + 1 : 0;
			if (numOverloadedSteps <= maxOverloadedSteps || IsDamaged) return false;

			chip.InternalState[BC547Chip.DamagedIndex] = 1;
			isOverloaded = false;
			return true;
		}

		public void Repair()
		{
			chip.InternalState[BC547Chip.DamagedIndex] = 0;
			isOverloaded = false;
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
