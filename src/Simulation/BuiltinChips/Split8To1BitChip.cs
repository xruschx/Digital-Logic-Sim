using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class Split8To1BitChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.Split_8To1Bit;
		public string Name => "8-1BIT";

		public ChipDescription CreateDescription() => CreateBitConversionChip(this, PinBitCount.Bit8, PinBitCount.Bit1, 1, 8);

		public void Process(SimChip chip)
		{
			uint in8 = chip.InputPins[0].State;
			chip.OutputPins[0].State = (in8 >> 7) & PinState.SingleBitMask;
			chip.OutputPins[1].State = (in8 >> 6) & PinState.SingleBitMask;
			chip.OutputPins[2].State = (in8 >> 5) & PinState.SingleBitMask;
			chip.OutputPins[3].State = (in8 >> 4) & PinState.SingleBitMask;
			chip.OutputPins[4].State = (in8 >> 3) & PinState.SingleBitMask;
			chip.OutputPins[5].State = (in8 >> 2) & PinState.SingleBitMask;
			chip.OutputPins[6].State = (in8 >> 1) & PinState.SingleBitMask;
			chip.OutputPins[7].State = (in8 >> 0) & PinState.SingleBitMask;
		}
	}
}
