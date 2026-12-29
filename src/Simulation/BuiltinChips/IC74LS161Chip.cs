using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// 4-bit synchronous binary counter with asynchronous reset
	public sealed class IC74LS161Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.IC_74LS161;
		public string Name => "74LS161";
		public string Summary => "4-bit synchronous binary counter";

		// Pin names are from the datasheet (with '/' for active-low, which is displayed as a line above the name), and pin IDs are the pin numbers
		// of the 16-pin package. The power pins are left out: 8 (GND) and 16 (VCC).
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("/MR", 1),
				CreatePinDescription("CP", 2),
				CreatePinDescription("CEP", 7),
				CreatePinDescription("CET", 10),
				CreatePinDescription("/PE", 9),
				CreatePinDescription("P0", 3),
				CreatePinDescription("P1", 4),
				CreatePinDescription("P2", 5),
				CreatePinDescription("P3", 6)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("Q0", 14),
				CreatePinDescription("Q1", 13),
				CreatePinDescription("Q2", 12),
				CreatePinDescription("Q3", 11),
				CreatePinDescription("TC", 15)
			];

			return CreateIntegratedCircuitDescription(this, inputPins, outputPins);
		}

		// Count, clock state. Clock starts out as high so that a clock input which is already high on startup isn't seen as a rising edge
		public uint[] CreateInternalState(uint[] savedState) => [0, 1];

		public void Process(SimChip chip)
		{
			const int countIndex = 0;
			const int clockOldIndex = 1;
			const uint maxCount = 0b1111;

			// Input pin order is defined in CreateDescription
			bool reset = !chip.InputPins[0].FirstBitHigh; // /MR
			bool clockHigh = chip.InputPins[1].FirstBitHigh; // CP
			bool countEnableParallel = chip.InputPins[2].FirstBitHigh; // CEP
			bool countEnableTrickle = chip.InputPins[3].FirstBitHigh; // CET
			bool load = !chip.InputPins[4].FirstBitHigh; // /PE
			const int firstDataPin = 5;

			bool isRisingEdge = clockHigh && chip.InternalState[clockOldIndex] == 0;
			chip.InternalState[clockOldIndex] = clockHigh ? 1u : 0;

			// Reset is asynchronous, and overrides the clock
			if (reset) chip.InternalState[countIndex] = 0;

			// New count only reaches the outputs on the next simulation step, so that counters sharing a clock can be chained together (see IC74LS173Chip)
			uint outputCount = chip.InternalState[countIndex];

			if (isRisingEdge && !reset)
			{
				// Loading overrides counting
				if (load) chip.InternalState[countIndex] = SimPin.ReadBits(chip.InputPins, firstDataPin, 4);
				else if (countEnableParallel && countEnableTrickle) chip.InternalState[countIndex] = (outputCount + 1) & maxCount;
			}

			SimPin.WriteBits(chip.OutputPins, 0, 4, outputCount);
			chip.OutputPins[4].State = countEnableTrickle && outputCount == maxCount ? 1u : 0; // TC
		}
	}
}
