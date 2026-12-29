using System;
using System.Linq;
using DigitalLogicSimEvoMod.Description;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation
{
	// Snapshot of the state of a sim chip and everything inside of it
	public class SimChipState
	{
		public int ID;
		public ChipType ChipType;
		public uint[] InternalState; // (excluding values set by the player, since these belong to the chip description)
		public PinSnapshot[] InputPins;
		public PinSnapshot[] OutputPins;
		public SimChipState[] SubChips;

		// Note: must not be called while the simulation is running on another thread
		public static SimChipState Capture(SimChip chip) => new()
		{
			ID = chip.ID,
			ChipType = chip.ChipType,
			InternalState = chip.InternalState[NumPlayerSetValues(chip)..],
			InputPins = Array.ConvertAll(chip.InputPins, CapturePin),
			OutputPins = Array.ConvertAll(chip.OutputPins, CapturePin),
			SubChips = Array.ConvertAll(chip.SubChips, Capture)
		};

		// Apply this state to the given chip. The chip (or any chip inside of it) may have been modified since the state was captured,
		// in which case only the parts that still exist are restored.
		public void ApplyTo(SimChip chip)
		{
			int numPlayerSetValues = NumPlayerSetValues(chip);
			// (may be shorter if saved by an older version, in which case the values that have been added since are left as they are)
			if (InternalState.Length <= chip.InternalState.Length - numPlayerSetValues)
			{
				InternalState.CopyTo(chip.InternalState, numPlayerSetValues);
			}

			ApplyToPins(InputPins, chip.InputPins, false);
			ApplyToPins(OutputPins, chip.OutputPins, chip.IsBuiltin);

			foreach (SimChipState subChipState in SubChips)
			{
				(bool found, SimChip subChip) = chip.TryGetSubChipFromID(subChipState.ID);
				if (found && subChip.ChipType == subChipState.ChipType) subChipState.ApplyTo(subChip);
			}
		}

		static void ApplyToPins(PinSnapshot[] pinStates, SimPin[] pins, bool drivenByChip)
		{
			foreach (PinSnapshot pinState in pinStates)
			{
				SimPin pin = pins.FirstOrDefault(p => p.ID == pinState.ID);

				// If the pin is no longer connected to anything, then its state would never be updated again
				if (pin == null || !(drivenByChip || pin.numInputConnections > 0)) continue;

				pin.State = pinState.State;
				pin.latestSourceID = pinState.SourceID;
				pin.latestSourceParentChipID = pinState.SourceChipID;
			}
		}

		static PinSnapshot CapturePin(SimPin pin) => new()
		{
			ID = pin.ID,
			State = pin.State,
			SourceID = pin.latestSourceID,
			SourceChipID = pin.latestSourceParentChipID
		};

		static int NumPlayerSetValues(SimChip chip) => chip.IsBuiltin ? Math.Min(chip.BuiltinChip.NumPlayerSetValues, chip.InternalState.Length) : 0;

		public struct PinSnapshot
		{
			public int ID;
			public uint State;
			public int SourceID;
			public int SourceChipID;
		}
	}
}
