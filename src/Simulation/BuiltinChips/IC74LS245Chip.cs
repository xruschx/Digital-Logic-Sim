using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// 8-bit bus transceiver: passes data from A to B, or from B to A
	public sealed class IC74LS245Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.IC_74LS245;
		public string Name => "74LS245";
		public string Summary => "Octal bus transceiver";

		// Pin names are from the datasheet (with '/' for active-low, which is displayed as a line above the name), and pin IDs are the pin numbers
		// of the 20-pin package. The power pins are left out: 10 (GND) and 20 (VCC).
		// Pins are either inputs or outputs in the simulation, so each of the bidirectional pins is split into two with the same name. For these, the ID
		// of the output is offset by the number of pins on the package. Both can safely be connected to the same bus, since an output is disconnected
		// whenever the input of the same name is in use.
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			const int outputID = 20;

			PinDescription[] inputPins =
			[
				CreatePinDescription("DIR", 1),
				CreatePinDescription("/E", 19),
				CreatePinDescription("A1", 2),
				CreatePinDescription("A2", 3),
				CreatePinDescription("A3", 4),
				CreatePinDescription("A4", 5),
				CreatePinDescription("A5", 6),
				CreatePinDescription("A6", 7),
				CreatePinDescription("A7", 8),
				CreatePinDescription("A8", 9),
				CreatePinDescription("B1", 18),
				CreatePinDescription("B2", 17),
				CreatePinDescription("B3", 16),
				CreatePinDescription("B4", 15),
				CreatePinDescription("B5", 14),
				CreatePinDescription("B6", 13),
				CreatePinDescription("B7", 12),
				CreatePinDescription("B8", 11)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("B1", outputID + 18),
				CreatePinDescription("B2", outputID + 17),
				CreatePinDescription("B3", outputID + 16),
				CreatePinDescription("B4", outputID + 15),
				CreatePinDescription("B5", outputID + 14),
				CreatePinDescription("B6", outputID + 13),
				CreatePinDescription("B7", outputID + 12),
				CreatePinDescription("B8", outputID + 11),
				CreatePinDescription("A1", outputID + 2),
				CreatePinDescription("A2", outputID + 3),
				CreatePinDescription("A3", outputID + 4),
				CreatePinDescription("A4", outputID + 5),
				CreatePinDescription("A5", outputID + 6),
				CreatePinDescription("A6", outputID + 7),
				CreatePinDescription("A7", outputID + 8),
				CreatePinDescription("A8", outputID + 9)
			];

			return CreateIntegratedCircuitDescription(this, inputPins, outputPins);
		}

		public void Process(SimChip chip)
		{
			const int numBits = 8;

			// Pin order is defined in CreateDescription
			bool aToB = chip.InputPins[0].FirstBitHigh; // DIR
			bool enabled = !chip.InputPins[1].FirstBitHigh; // /E
			const int firstInputPinA = 2;
			const int firstInputPinB = firstInputPinA + numBits;
			const int firstOutputPinB = 0;
			const int firstOutputPinA = firstOutputPinB + numBits;

			if (enabled && aToB) SimPin.WriteBits(chip.OutputPins, firstOutputPinB, numBits, SimPin.ReadBits(chip.InputPins, firstInputPinA, numBits));
			else SimPin.DisconnectAll(chip.OutputPins, firstOutputPinB, numBits);

			if (enabled && !aToB) SimPin.WriteBits(chip.OutputPins, firstOutputPinA, numBits, SimPin.ReadBits(chip.InputPins, firstInputPinB, numBits));
			else SimPin.DisconnectAll(chip.OutputPins, firstOutputPinA, numBits);
		}
	}
}
