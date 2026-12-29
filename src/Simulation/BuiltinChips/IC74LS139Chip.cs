using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Two 2-to-4 line decoders
	public sealed class IC74LS139Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.IC_74LS139;
		public string Name => "74LS139";
		public string Summary => "Dual 2-line to 4-line decoder";

		// Pin names are from the datasheet (with '/' for active-low, which is displayed as a line above the name), and pin IDs are the pin numbers
		// of the 16-pin package. The power pins are left out: 8 (GND) and 16 (VCC).
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("A0a", 2),
				CreatePinDescription("A1a", 3),
				CreatePinDescription("/Ea", 1),
				CreatePinDescription("A0b", 14),
				CreatePinDescription("A1b", 13),
				CreatePinDescription("/Eb", 15)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("/O0a", 4),
				CreatePinDescription("/O1a", 5),
				CreatePinDescription("/O2a", 6),
				CreatePinDescription("/O3a", 7),
				CreatePinDescription("/O0b", 12),
				CreatePinDescription("/O1b", 11),
				CreatePinDescription("/O2b", 10),
				CreatePinDescription("/O3b", 9)
			];

			return CreateIntegratedCircuitDescription(this, inputPins, outputPins);
		}

		public void Process(SimChip chip)
		{
			ProcessDecoder(chip, 0);
			ProcessDecoder(chip, 1);
		}

		static void ProcessDecoder(SimChip chip, int index)
		{
			// Pin order is defined in CreateDescription
			int firstInputPin = index * 3;
			uint select = SimPin.ReadBits(chip.InputPins, firstInputPin, 2);
			bool enabled = !chip.InputPins[firstInputPin + 2].FirstBitHigh; // /E

			// Selected output is low, all others are high
			uint selectedBit = enabled ? 1u << (int)select : 0;
			SimPin.WriteBits(chip.OutputPins, index * 4, 4, ~selectedBit);
		}
	}
}
