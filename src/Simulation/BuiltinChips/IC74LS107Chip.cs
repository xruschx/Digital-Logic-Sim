using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Two negative-edge-triggered JK flip-flops with clear
	public sealed class IC74LS107Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.IC_74LS107;
		public string Name => "74LS107";
		public string Summary => "Dual JK flip-flop";

		// Pin names are from the datasheet (with '/' for active-low, which is displayed as a line above the name), and pin IDs are the pin numbers
		// of the 14-pin package. The power pins are left out: 7 (GND) and 14 (VCC).
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("J1", 1),
				CreatePinDescription("K1", 4),
				CreatePinDescription("CLK1", 12),
				CreatePinDescription("/CLR1", 13),
				CreatePinDescription("J2", 8),
				CreatePinDescription("K2", 11),
				CreatePinDescription("CLK2", 9),
				CreatePinDescription("/CLR2", 10)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("Q1", 3),
				CreatePinDescription("/Q1", 2),
				CreatePinDescription("Q2", 5),
				CreatePinDescription("/Q2", 6)
			];

			return CreateIntegratedCircuitDescription(this, inputPins, outputPins);
		}

		// Stored bit and clock state of each flip-flop. Clocks start out as low so that a clock input which is already low on startup isn't seen as a falling edge
		public uint[] CreateInternalState(uint[] savedState) => [0, 0, 0, 0];

		public void Process(SimChip chip)
		{
			ProcessFlipFlop(chip, 0);
			ProcessFlipFlop(chip, 1);
		}

		static void ProcessFlipFlop(SimChip chip, int index)
		{
			int storedBitIndex = index * 2;
			int clockOldIndex = storedBitIndex + 1;

			// Pin order is defined in CreateDescription
			int firstInputPin = index * 4;
			bool j = chip.InputPins[firstInputPin].FirstBitHigh;
			bool k = chip.InputPins[firstInputPin + 1].FirstBitHigh;
			bool clockHigh = chip.InputPins[firstInputPin + 2].FirstBitHigh;
			bool clear = !chip.InputPins[firstInputPin + 3].FirstBitHigh; // /CLR
			int firstOutputPin = index * 2;

			bool isFallingEdge = !clockHigh && chip.InternalState[clockOldIndex] == 1;
			chip.InternalState[clockOldIndex] = clockHigh ? 1u : 0;

			// Clear is asynchronous, and overrides the clock
			if (clear) chip.InternalState[storedBitIndex] = 0;

			// New state only reaches the outputs on the next simulation step, so that flip-flops sharing a clock can be chained together (see IC74LS173Chip)
			uint outputBit = chip.InternalState[storedBitIndex];

			if (isFallingEdge && !clear)
			{
				bool stored = outputBit == 1;
				bool storedNew = stored ? !k : j; // J sets, K resets, and both together toggle
				chip.InternalState[storedBitIndex] = storedNew ? 1u : 0;
			}

			chip.OutputPins[firstOutputPin].State = outputBit; // Q
			chip.OutputPins[firstOutputPin + 1].State = outputBit ^ 1; // /Q
		}
	}
}
