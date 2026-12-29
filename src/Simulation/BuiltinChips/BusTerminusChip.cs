using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// End point of a bus (of any bit count)
	public sealed class BusTerminusChip(ChipType chipType, PinBitCount bitCount) : IBuiltinChip
	{
		public ChipType ChipType => chipType;
		public string Name => $"BUS-TERMINUS-{(int)bitCount}";

		public ChipDescription CreateDescription()
		{
			PinDescription[] inputs = [CreatePinDescription(BusChip.GetName(bitCount), 0, bitCount)];
			return CreateBuiltinChipDescription(this, BusChip.GetSize(bitCount), BusChip.Colour, inputs, null, null, NameDisplayLocation.Hidden);
		}

		public void Process(SimChip chip)
		{
			// Nothing to simulate
		}
	}
}
