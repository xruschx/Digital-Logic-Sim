using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// 3-to-8 line decoder
	public sealed class IC74LS138Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.IC_74LS138;
		public string Name => "74LS138";
		public string Summary => "3-to-8 line decoder";

		// Pin names are from the datasheet (with '/' for active-low, which is displayed as a line above the name), and pin IDs are the pin numbers
		// of the 16-pin package. The power pins are left out: 8 (GND) and 16 (VCC).
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("A", 1),
				CreatePinDescription("B", 2),
				CreatePinDescription("C", 3),
				CreatePinDescription("G1", 6),
				CreatePinDescription("/G2A", 4),
				CreatePinDescription("/G2B", 5)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("/Y0", 15),
				CreatePinDescription("/Y1", 14),
				CreatePinDescription("/Y2", 13),
				CreatePinDescription("/Y3", 12),
				CreatePinDescription("/Y4", 11),
				CreatePinDescription("/Y5", 10),
				CreatePinDescription("/Y6", 9),
				CreatePinDescription("/Y7", 7)
			];

			return CreateIntegratedCircuitDescription(this, inputPins, outputPins);
		}

		public void Process(SimChip chip)
		{
			// Input pin order is defined in CreateDescription
			uint select = SimPin.ReadBits(chip.InputPins, 0, 3);
			bool enabled = chip.InputPins[3].FirstBitHigh && !chip.InputPins[4].FirstBitHigh && !chip.InputPins[5].FirstBitHigh; // G1, /G2A, /G2B

			// Selected output is low, all others are high
			uint selectedBit = enabled ? 1u << (int)select : 0;
			SimPin.WriteBits(chip.OutputPins, 0, 8, ~selectedBit);
		}
	}
}
