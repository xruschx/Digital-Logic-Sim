using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Engine;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class Rom256x16Chip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.Rom_256x16;
		public string Name => "ROM 256\u00d716";
		public int NumPlayerSetValues => 256; // rom contents

		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("ADDRESS", 0, PinBitCount.Bit8)
			];
			PinDescription[] outputPins =
			[
				CreatePinDescription("OUT B", 1, PinBitCount.Bit8),
				CreatePinDescription("OUT A", 2, PinBitCount.Bit8)
			];

			Color col = new(0.25f, 0.35f, 0.5f);
			Vector2 size = new(GridSize * 12, SubChipInstance.MinChipHeightForPins(inputPins, outputPins));

			return CreateBuiltinChipDescription(this, size, col, inputPins, outputPins);
		}

		public void Process(SimChip chip)
		{
			const int ByteMask = 0b11111111;
			uint address = PinState.GetBitStates(chip.InputPins[0].State);
			uint data = chip.InternalState[address];
			chip.OutputPins[0].State = (ushort)((data >> 8) & ByteMask);
			chip.OutputPins[1].State = (ushort)(data & ByteMask);
		}
	}
}
