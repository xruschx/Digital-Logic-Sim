using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Four 2-to-1 line data selectors with common select and enable
	public sealed class IC74LS157Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.IC_74LS157;
		public string Name => "74LS157";
		public string Summary => "Quad 2-to-1 line data selector";

		// Pin names are from the datasheet (with '/' for active-low, which is displayed as a line above the name), and pin IDs are the pin numbers
		// of the 16-pin package. The power pins are left out: 8 (GND) and 16 (VCC).
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("I0a", 2),
				CreatePinDescription("I1a", 3),
				CreatePinDescription("I0b", 5),
				CreatePinDescription("I1b", 6),
				CreatePinDescription("I0c", 14),
				CreatePinDescription("I1c", 13),
				CreatePinDescription("I0d", 11),
				CreatePinDescription("I1d", 10),
				CreatePinDescription("S", 1),
				CreatePinDescription("/E", 15)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("Za", 4),
				CreatePinDescription("Zb", 7),
				CreatePinDescription("Zc", 12),
				CreatePinDescription("Zd", 9)
			];

			return CreateIntegratedCircuitDescription(this, inputPins, outputPins);
		}

		public void Process(SimChip chip)
		{
			// Input pin order is defined in CreateDescription
			int selected = chip.InputPins[8].FirstBitHigh ? 1 : 0; // S
			bool enabled = !chip.InputPins[9].FirstBitHigh; // /E

			for (int i = 0; i < 4; i++)
			{
				// Note: outputs are low when disabled (they're not 3-state)
				chip.OutputPins[i].State = enabled ? chip.InputPins[i * 2 + selected].State & 1 : 0;
			}
		}
	}
}
