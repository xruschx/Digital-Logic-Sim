using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class Merge1To4BitChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.Merge_1To4Bit;
		public string Name => "1-4BIT";

		public ChipDescription CreateDescription() => CreateBitConversionChip(this, PinBitCount.Bit1, PinBitCount.Bit4, 4, 1);

		public void Process(SimChip chip)
		{
			uint stateA = chip.InputPins[3].State & PinState.SingleBitMask; // lsb
			uint stateB = chip.InputPins[2].State & PinState.SingleBitMask;
			uint stateC = chip.InputPins[1].State & PinState.SingleBitMask;
			uint stateD = chip.InputPins[0].State & PinState.SingleBitMask;
			chip.OutputPins[0].State = stateA | stateB << 1 | stateC << 2 | stateD << 3;
		}
	}
}
