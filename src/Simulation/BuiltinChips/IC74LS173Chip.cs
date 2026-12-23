using DLS.Description;
using DLS.DigitalLogicSim;
using Seb.Engine;
using static DLS.DigitalLogicSim.BuiltinChipCreator;
using static DLS.Graphics.DrawSettings;

namespace DLS.Simulation
{
	// 4-bit D-type register with 3-state outputs
	public sealed class IC74LS173Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.IC_74LS173;
		public string Name => "74LS173";

		// Pin names are from the datasheet (with '/' for active-low, which is displayed as a line above the name), and pin IDs are the pin numbers
		// of the 16-pin package. The power pins are left out: 8 (GND) and 16 (VCC).
		// Note: order of the pins must match the order used in Process.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("CLR", 15),
				CreatePinDescription("M", 1),
				CreatePinDescription("N", 2),
				CreatePinDescription("/G1", 9),
				CreatePinDescription("/G2", 10),
				CreatePinDescription("CLK", 7),
				CreatePinDescription("1D", 14),
				CreatePinDescription("2D", 13),
				CreatePinDescription("3D", 12),
				CreatePinDescription("4D", 11)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("1Q", 3),
				CreatePinDescription("2Q", 4),
				CreatePinDescription("3Q", 5),
				CreatePinDescription("4Q", 6)
			];

			Vector2 size = new(CalculateGridSnappedWidth(GridSize * 12), SubChipInstance.MinChipHeightForPins(inputPins, outputPins));

			return CreateBuiltinChipDescription(this, size, ChipCol_IntegratedCircuit, inputPins, outputPins);
		}

		// Stored bits, clock state. Clock starts out as high so that a clock input which is already high on startup isn't seen as a rising edge
		public uint[] CreateInternalState(uint[] savedState) => [0, 1];

		public void Process(SimChip chip)
		{
			const int storedBitsIndex = 0;
			const int clockOldIndex = 1;

			// Input pin order is defined in CreateDescription
			bool clear = chip.InputPins[0].FirstBitHigh;
			bool outputDisabled = chip.InputPins[1].FirstBitHigh || chip.InputPins[2].FirstBitHigh; // M, N
			bool loadDisabled = chip.InputPins[3].FirstBitHigh || chip.InputPins[4].FirstBitHigh; // /G1, /G2
			bool clockHigh = chip.InputPins[5].FirstBitHigh;
			const int firstDataPin = 6;

			bool isRisingEdge = clockHigh && chip.InternalState[clockOldIndex] == 0;
			chip.InternalState[clockOldIndex] = clockHigh ? 1u : 0;

			// Clear is asynchronous, and overrides the clock
			if (clear) chip.InternalState[storedBitsIndex] = 0;

			// Newly loaded data only reaches the outputs on the next simulation step. This represents the propagation delay of the chip, and
			// is needed for registers sharing a clock to be chained together (otherwise data could pass through several of them on a single edge)
			uint outputBits = chip.InternalState[storedBitsIndex];

			if (isRisingEdge && !clear && !loadDisabled)
			{
				chip.InternalState[storedBitsIndex] = SimPin.Read4Bits(chip.InputPins, firstDataPin);
			}

			for (int i = 0; i < 4; i++)
			{
				if (outputDisabled) PinState.SetAllDisconnected(ref chip.OutputPins[i].State);
				else chip.OutputPins[i].State = (outputBits >> i) & 1;
			}
		}
	}
}
