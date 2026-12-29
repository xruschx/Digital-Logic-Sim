using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class Split4To1BitChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.Split_4To1Bit;
		public string Name => "4-1BIT";

		public ChipDescription CreateDescription() => CreateBitConversionChip(this, PinBitCount.Bit4, PinBitCount.Bit1, 1, 4);

		public void Process(SimChip chip)
		{
			uint inState4Bit = chip.InputPins[0].State;
			chip.OutputPins[0].State = (inState4Bit >> 3) & PinState.SingleBitMask;
			chip.OutputPins[1].State = (inState4Bit >> 2) & PinState.SingleBitMask;
			chip.OutputPins[2].State = (inState4Bit >> 1) & PinState.SingleBitMask;
			chip.OutputPins[3].State = (inState4Bit >> 0) & PinState.SingleBitMask;
		}
	}
}
