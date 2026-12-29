using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Engine;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class DisplayDotChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.DisplayDot;
		public string Name => "DOT DISPLAY";

		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("ADDRESS", 0, PinBitCount.Bit8),
				CreatePinDescription("PIXEL IN", 1),
				CreatePinDescription("RESET", 2),
				CreatePinDescription("WRITE", 3),
				CreatePinDescription("REFRESH", 4),
				CreatePinDescription("CLOCK", 5)
			];

			PinDescription[] outputPins =
			[
				CreatePinDescription("PIXEL OUT", 6)
			];

			float height = SubChipInstance.MinChipHeightForPins(inputPins, null);
			float width = height;
			float displayWidth = height - GridSize * 2;

			Color col = new(0.1f, 0.1f, 0.1f);
			Vector2 size = new(width, height);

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
			uint pixelInputPin = chip.InputPins[1].State;
			uint resetPin = chip.InputPins[2].State;
			uint writePin = chip.InputPins[3].State;
			uint refreshPin = chip.InputPins[4].State;
			uint clockPin = chip.InputPins[5].State;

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
					uint data = PinState.GetBitStates(pixelInputPin);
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
			ushort pixelState = (ushort)chip.InternalState[PinState.GetBitStates(addressPin)];
			chip.OutputPins[0].State = pixelState;
		}
	}
}
