using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// 64-bit random access memory (16 words of 4 bits) with inverted 3-state outputs
	public sealed class IC74189Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.IC_74189;
		public string Name => "74189";
		public string Summary => "64-bit random access memory";

		// Pin names are from the datasheet (with '/' for active-low, which is displayed as a line above the name), and pin IDs are the pin numbers
		// of the 16-pin package. The power pins are left out: 8 (GND) and 16 (VCC).
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("A0", 1),
				CreatePinDescription("A1", 15),
				CreatePinDescription("A2", 14),
				CreatePinDescription("A3", 13),
				CreatePinDescription("/CS", 2),
				CreatePinDescription("/WE", 3),
				CreatePinDescription("D0", 4),
				CreatePinDescription("D1", 6),
				CreatePinDescription("D2", 10),
				CreatePinDescription("D3", 12)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("/O0", 5),
				CreatePinDescription("/O1", 7),
				CreatePinDescription("/O2", 9),
				CreatePinDescription("/O3", 11)
			];

			return CreateIntegratedCircuitDescription(this, inputPins, outputPins);
		}

		// Memory contents are random until written to
		public uint[] CreateInternalState(uint[] savedState)
		{
			uint[] state = new uint[16];
			for (int i = 0; i < state.Length; i++)
			{
				state[i] = (uint)Simulator.rng.Next(0, 16);
			}

			return state;
		}

		public void Process(SimChip chip)
		{
			// Input pin order is defined in CreateDescription
			uint address = SimPin.ReadBits(chip.InputPins, 0, 4);
			bool selected = !chip.InputPins[4].FirstBitHigh; // /CS
			bool write = !chip.InputPins[5].FirstBitHigh; // /WE
			const int firstDataPin = 6;

			// Note: there is no clock, so data is written for as long as the write input is low
			if (selected && write) chip.InternalState[address] = SimPin.ReadBits(chip.InputPins, firstDataPin, 4);

			// Outputs are only active when reading, and are the complement of the stored data
			if (selected && !write) SimPin.WriteBits(chip.OutputPins, 0, 4, ~chip.InternalState[address]);
			else SimPin.DisconnectAll(chip.OutputPins, 0, 4);
		}
	}
}
