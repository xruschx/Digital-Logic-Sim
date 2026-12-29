using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class Merge4To8BitChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.Merge_4To8Bit;
		public string Name => "4-8BIT";

		public ChipDescription CreateDescription() => CreateBitConversionChip(this, PinBitCount.Bit4, PinBitCount.Bit8, 2, 1);

		public void Process(SimChip chip)
		{
			SimPin in4A = chip.InputPins[0];
			SimPin in4B = chip.InputPins[1];
			SimPin out8 = chip.OutputPins[0];
			PinState.Set8BitFrom4BitSources(ref out8.State, in4B.State, in4A.State);
		}
	}
}
