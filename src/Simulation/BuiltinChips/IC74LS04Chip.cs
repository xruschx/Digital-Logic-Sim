using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Six inverters
	public sealed class IC74LS04Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.IC_74LS04;
		public string Name => "74LS04";
		public string Summary => "Hex inverter";

		// Pin names are from the datasheet (with '/' for active-low, which is displayed as a line above the name), and pin IDs are the pin numbers
		// of the 14-pin package. The power pins are left out: 7 (GND) and 14 (VCC).
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("A1", 1),
				CreatePinDescription("A2", 3),
				CreatePinDescription("A3", 5),
				CreatePinDescription("A4", 9),
				CreatePinDescription("A5", 11),
				CreatePinDescription("A6", 13)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("Y1", 2),
				CreatePinDescription("Y2", 4),
				CreatePinDescription("Y3", 6),
				CreatePinDescription("Y4", 8),
				CreatePinDescription("Y5", 10),
				CreatePinDescription("Y6", 12)
			];

			return CreateIntegratedCircuitDescription(this, inputPins, outputPins);
		}

		public void Process(SimChip chip)
		{
			for (int i = 0; i < chip.InputPins.Length; i++)
			{
				chip.OutputPins[i].State = ~chip.InputPins[i].State & 1;
			}
		}
	}
}
