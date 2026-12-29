using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Engine;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class DisplayRGBChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.DisplayRGB;
		public string Name => "RGB DISPLAY";

		public ChipDescription CreateDescription()
		{
			float height = GridSize * 21;
			float width = height;
			float displayWidth = height - GridSize * 2;

			Color col = new(0.1f, 0.1f, 0.1f);
			Vector2 size = new(width, height);

			PinDescription[] inputPins =
			[
				CreatePinDescription("ADDRESS", 0, PinBitCount.Bit8),
				CreatePinDescription("RED", 1, PinBitCount.Bit4),
				CreatePinDescription("GREEN", 2, PinBitCount.Bit4),
				CreatePinDescription("BLUE", 3, PinBitCount.Bit4),
				CreatePinDescription("RESET", 4),
				CreatePinDescription("WRITE", 5),
				CreatePinDescription("REFRESH", 6),
				CreatePinDescription("CLOCK", 7)
			];

			PinDescription[] outputPins =
			[
				CreatePinDescription("R OUT", 8, PinBitCount.Bit4),
				CreatePinDescription("G OUT", 9, PinBitCount.Bit4),
				CreatePinDescription("B OUT", 10, PinBitCount.Bit4)
			];

			DisplayDescription[] displays =
			[
				new()
				{
					Position = Vector2.zero,
					Scale = displayWidth,
					SubChipID = -1
				}
			];

			return CreateBuiltinChipDescription(this, size, col, inputPins, outputPins, displays, NameDisplayLocation.Hidden);
		}

		// First 256 values = display buffer, next 256 values = back buffer, last value = clock state (to allow edge-trigger behaviour)
		public uint[] CreateInternalState(uint[] savedState) => new uint[256 * 2 + 1];

		public void Process(SimChip chip)
		{
			const uint addressSpace = 256;
			uint addressPin = chip.InputPins[0].State;
			uint redPin = chip.InputPins[1].State;
			uint greenPin = chip.InputPins[2].State;
			uint bluePin = chip.InputPins[3].State;
			uint resetPin = chip.InputPins[4].State;
			uint writePin = chip.InputPins[5].State;
			uint refreshPin = chip.InputPins[6].State;
			uint clockPin = chip.InputPins[7].State;

			// Detect clock rising edge
			bool clockHigh = PinState.FirstBitHigh(clockPin);
			bool isRisingEdge = clockHigh && chip.InternalState[^1] == 0;
			chip.InternalState[^1] = clockHigh ? 1u : 0;

			if (isRisingEdge)
			{
				// Clear back buffer
				if (PinState.FirstBitHigh(resetPin))
				{
					for (int i = 0; i < addressSpace; i++)
					{
						chip.InternalState[i + addressSpace] = 0;
					}
				}
				// Write to back-buffer
				else if (PinState.FirstBitHigh(writePin))
				{
					uint addressIndex = PinState.GetBitStates(addressPin) + addressSpace;
					uint data = (uint)(PinState.GetBitStates(redPin) | (PinState.GetBitStates(greenPin) << 4) | (PinState.GetBitStates(bluePin) << 8));
					chip.InternalState[addressIndex] = data;
				}

				// Copy back-buffer to display buffer
				if (PinState.FirstBitHigh(refreshPin))
				{
					for (int i = 0; i < addressSpace; i++)
					{
						chip.InternalState[i] = chip.InternalState[i + addressSpace];
					}
				}
			}

			// Output current pixel colour
			uint colData = chip.InternalState[PinState.GetBitStates(addressPin)];
			chip.OutputPins[0].State = (ushort)((colData >> 0) & 0b1111); // red
			chip.OutputPins[1].State = (ushort)((colData >> 4) & 0b1111); // green
			chip.OutputPins[2].State = (ushort)((colData >> 8) & 0b1111); // blue
		}
	}
}
