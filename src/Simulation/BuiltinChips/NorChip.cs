using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class NorChip() : LogicGateChip(ChipType.Nor, "NOR", new(133 / 255f, 99 / 255f, 0))
	{
		public override void Process(SimChip chip) => chip.OutputPins[0].State = ~(chip.InputPins[0].State | chip.InputPins[1].State) & 1;
	}
}
