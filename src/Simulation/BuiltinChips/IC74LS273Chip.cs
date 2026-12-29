using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// 8-bit D-type register with reset
	public sealed class IC74LS273Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.IC_74LS273;
		public string Name => "74LS273";
		public string Summary => "Octal D flip-flop";

		// Pin names are from the datasheet (with '/' for active-low, which is displayed as a line above the name), and pin IDs are the pin numbers
		// of the 20-pin package. The power pins are left out: 10 (GND) and 20 (VCC).
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("/RD", 1),
				CreatePinDescription("T", 11),
				CreatePinDescription("1D", 3),
				CreatePinDescription("2D", 4),
				CreatePinDescription("3D", 7),
				CreatePinDescription("4D", 8),
				CreatePinDescription("5D", 13),
				CreatePinDescription("6D", 14),
				CreatePinDescription("7D", 17),
				CreatePinDescription("8D", 18)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("1Q", 2),
				CreatePinDescription("2Q", 5),
				CreatePinDescription("3Q", 6),
				CreatePinDescription("4Q", 9),
				CreatePinDescription("5Q", 12),
				CreatePinDescription("6Q", 15),
				CreatePinDescription("7Q", 16),
				CreatePinDescription("8Q", 19)
			];

			return CreateIntegratedCircuitDescription(this, inputPins, outputPins);
		}

		// Stored bits, clock state. Clock starts out as high so that a clock input which is already high on startup isn't seen as a rising edge
		public uint[] CreateInternalState(uint[] savedState) => [0, 1];

		public void Process(SimChip chip)
		{
			const int storedBitsIndex = 0;
			const int clockOldIndex = 1;
			const int numBits = 8;

			// Input pin order is defined in CreateDescription
			bool reset = !chip.InputPins[0].FirstBitHigh; // /RD
			bool clockHigh = chip.InputPins[1].FirstBitHigh; // T
			const int firstDataPin = 2;

			bool isRisingEdge = clockHigh && chip.InternalState[clockOldIndex] == 0;
			chip.InternalState[clockOldIndex] = clockHigh ? 1u : 0;

			// Reset is asynchronous, and overrides the clock
			if (reset) chip.InternalState[storedBitsIndex] = 0;

			// Newly loaded data only reaches the outputs on the next simulation step, so that registers sharing a clock can be chained together (see IC74LS173Chip)
			uint outputBits = chip.InternalState[storedBitsIndex];

			if (isRisingEdge && !reset) chip.InternalState[storedBitsIndex] = SimPin.ReadBits(chip.InputPins, firstDataPin, numBits);

			SimPin.WriteBits(chip.OutputPins, 0, numBits, outputBits);
		}
	}
}
