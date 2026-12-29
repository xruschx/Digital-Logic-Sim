using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Engine;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Input or output pin of any bit count (not a chip, but convenient to treat it as one)
	public sealed class InputOutputPinChip(ChipType chipType, bool isInput, PinBitCount bitCount) : IBuiltinChip
	{
		readonly string pinName = isInput ? "IN" : "OUT";

		public ChipType ChipType => chipType;
		public string Name => $"{pinName}-{(int)bitCount}";

		public ChipDescription CreateDescription()
		{
			PinDescription[] pins = [CreatePinDescription(pinName, 0, bitCount)];
			return CreateBuiltinChipDescription(this, Vector2.zero, Color.clear, isInput ? pins : null, isInput ? null : pins);
		}

		public void Process(SimChip chip)
		{
			// Nothing to simulate
		}
	}
}
