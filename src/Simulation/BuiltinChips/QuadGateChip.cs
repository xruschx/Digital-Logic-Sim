using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Base class for integrated circuits containing four independent 2-input gates.
	// These all have the same pinout, and only differ in the logic function of their gates.
	public abstract class QuadGateChip : IBuiltinChip
	{
		const int NumGates = 4;

		public abstract ChipType ChipType { get; }
		public abstract string Name { get; }
		public abstract string Summary { get; }

		// Logic function of a single gate (inputs and output are either 0 or 1)
		protected abstract uint CalculateGate(uint a, uint b);

		// Pin names are from the datasheets, and pin IDs are the pin numbers of the 14-pin package.
		// The power pins are left out: 7 (GND) and 14 (VCC).
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("A1", 1),
				CreatePinDescription("B1", 2),
				CreatePinDescription("A2", 4),
				CreatePinDescription("B2", 5),
				CreatePinDescription("A3", 9),
				CreatePinDescription("B3", 10),
				CreatePinDescription("A4", 12),
				CreatePinDescription("B4", 13)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("Y1", 3),
				CreatePinDescription("Y2", 6),
				CreatePinDescription("Y3", 8),
				CreatePinDescription("Y4", 11)
			];

			return CreateIntegratedCircuitDescription(this, inputPins, outputPins);
		}

		public void Process(SimChip chip)
		{
			for (int i = 0; i < NumGates; i++)
			{
				uint a = chip.InputPins[i * 2].State & 1;
				uint b = chip.InputPins[i * 2 + 1].State & 1;
				chip.OutputPins[i].State = CalculateGate(a, b);
			}
		}
	}
}
