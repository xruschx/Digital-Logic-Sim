using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class Split8To4BitChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.Split_8To4Bit;
		public string Name => "8-4BIT";

		public ChipDescription CreateDescription() => CreateBitConversionChip(this, PinBitCount.Bit8, PinBitCount.Bit4, 1, 2);

		public void Process(SimChip chip)
		{
			SimPin in8 = chip.InputPins[0];
			SimPin out4A = chip.OutputPins[0];
			SimPin out4B = chip.OutputPins[1];
			PinState.Set4BitFrom8BitSource(ref out4A.State, in8.State, false);
			PinState.Set4BitFrom8BitSource(ref out4B.State, in8.State, true);
		}
	}
}
