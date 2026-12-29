using System;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Engine;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class Ram8BitChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.dev_Ram_8Bit;
		public string Name => "dev.RAM-8";

		public ChipDescription CreateDescription()
		{
			Color col = new(0.85f, 0.45f, 0.3f);

			PinDescription[] inputPins =
			[
				CreatePinDescription("ADDRESS", 0, PinBitCount.Bit8),
				CreatePinDescription("DATA", 1, PinBitCount.Bit8),
				CreatePinDescription("WRITE", 2),
				CreatePinDescription("RESET", 3),
				CreatePinDescription("CLOCK", 4)
			];
			PinDescription[] outputPins = [CreatePinDescription("OUT", 5, PinBitCount.Bit8)];
			Vector2 size = new(GridSize * 10, SubChipInstance.MinChipHeightForPins(inputPins, outputPins));

			return CreateBuiltinChipDescription(this, size, col, inputPins, outputPins);
		}

		public uint[] CreateInternalState(uint[] savedState)
		{
			uint[] state = new uint[256 + 1]; // +1 for clock state (to allow edge-trigger behaviour)

			// Initialize memory contents to random state
			Span<byte> randomBytes = stackalloc byte[4];
			for (int i = 0; i < state.Length - 1; i++)
			{
				Simulator.rng.NextBytes(randomBytes);
				state[i] = BitConverter.ToUInt32(randomBytes);
			}

			return state;
		}

		public void Process(SimChip chip)
		{
			uint addressPin = chip.InputPins[0].State;
			uint dataPin = chip.InputPins[1].State;
			uint writeEnablePin = chip.InputPins[2].State;
			uint resetPin = chip.InputPins[3].State;
			uint clockPin = chip.InputPins[4].State;

			// Detect clock rising edge
			bool clockHigh = PinState.FirstBitHigh(clockPin);
			bool isRisingEdge = clockHigh && chip.InternalState[^1] == 0;
			chip.InternalState[^1] = clockHigh ? 1u : 0;

			// Write/Reset on rising edge
			if (isRisingEdge)
			{
				if (PinState.FirstBitHigh(resetPin))
				{
					for (int i = 0; i < 256; i++)
					{
						chip.InternalState[i] = 0;
					}
				}
				else if (PinState.FirstBitHigh(writeEnablePin))
				{
					chip.InternalState[PinState.GetBitStates(addressPin)] = PinState.GetBitStates(dataPin);
				}
			}

			// Output data at current address
			chip.OutputPins[0].State = (ushort)chip.InternalState[PinState.GetBitStates(addressPin)];
		}
	}
}
