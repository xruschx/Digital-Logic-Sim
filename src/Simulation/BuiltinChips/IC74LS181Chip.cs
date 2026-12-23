using DLS.Description;
using DLS.DigitalLogicSim;
using Seb.Engine;
using static DLS.DigitalLogicSim.BuiltinChipCreator;
using static DLS.Graphics.DrawSettings;

namespace DLS.Simulation
{
	// 4-bit arithmetic logic unit
	public sealed class IC74LS181Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.IC_74LS181;
		public string Name => "74LS181";

		// Pin names are from the datasheet (with '/' for active-low, which is displayed as a line above the name), and pin IDs are the pin numbers
		// of the 24-pin package. The power pins are left out: 12 (GND) and 24 (VCC).
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("/A0", 2),
				CreatePinDescription("/A1", 23),
				CreatePinDescription("/A2", 21),
				CreatePinDescription("/A3", 19),
				CreatePinDescription("/B0", 1),
				CreatePinDescription("/B1", 22),
				CreatePinDescription("/B2", 20),
				CreatePinDescription("/B3", 18),
				CreatePinDescription("S0", 6),
				CreatePinDescription("S1", 5),
				CreatePinDescription("S2", 4),
				CreatePinDescription("S3", 3),
				CreatePinDescription("M", 8),
				CreatePinDescription("Cn", 7)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("/F0", 9),
				CreatePinDescription("/F1", 10),
				CreatePinDescription("/F2", 11),
				CreatePinDescription("/F3", 13),
				CreatePinDescription("A=B", 14),
				CreatePinDescription("Cn+4", 16),
				CreatePinDescription("/G", 17),
				CreatePinDescription("/P", 15)
			];

			Vector2 size = new(CalculateGridSnappedWidth(GridSize * 12), SubChipInstance.MinChipHeightForPins(inputPins, outputPins));

			return CreateBuiltinChipDescription(this, size, ChipCol_IntegratedCircuit, inputPins, outputPins);
		}

		public void Process(SimChip chip)
		{
			const uint mask = 0b1111;

			// Input pin order is defined in CreateDescription
			uint notA = SimPin.Read4Bits(chip.InputPins, 0);
			uint notB = SimPin.Read4Bits(chip.InputPins, 4);
			bool s0 = chip.InputPins[8].FirstBitHigh;
			bool s1 = chip.InputPins[9].FirstBitHigh;
			bool s2 = chip.InputPins[10].FirstBitHigh;
			bool s3 = chip.InputPins[11].FirstBitHigh;
			bool logicMode = chip.InputPins[12].FirstBitHigh; // M
			uint carryIn = chip.InputPins[13].FirstBitHigh ? 1u : 0;

			// The function select inputs determine the propagate and generate signals of each bit (see logic diagram in datasheet).
			// A bit that generates a carry always propagates as well, which means that the carry lookahead logic is equivalent to
			// simply adding these two values together.
			uint propagate = ~((s3 ? notA & notB : 0) | (s2 ? notA & ~notB : 0)) & mask;
			uint generate = ~(notA | (s1 ? ~notB : 0) | (s0 ? notB : 0)) & mask;
			uint sumWithoutCarry = propagate + generate;
			uint sum = sumWithoutCarry + carryIn;

			// Internal carries are inhibited in logic mode (this doesn't affect the carry outputs though)
			uint result = logicMode ? propagate ^ generate : sum;
			uint notF = ~result & mask;

			for (int i = 0; i < 4; i++)
			{
				chip.OutputPins[i].State = (notF >> i) & 1;
			}

			// Note: A=B is an open-collector output on the real chip, but here it is driven high since there are no pull-up resistors
			chip.OutputPins[4].State = notF == mask ? 1u : 0;
			chip.OutputPins[5].State = sum > mask ? 1u : 0; // Cn+4
			chip.OutputPins[6].State = sumWithoutCarry > mask ? 0 : 1u; // /G
			chip.OutputPins[7].State = propagate == mask ? 0 : 1u; // /P
		}
	}
}
