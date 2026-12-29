using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class NorChip() : LogicGateChip(ChipType.Nor, "NOR", new(0.93f, 0.53f, 0.06f))
	{
		public override void Process(SimChip chip) => chip.OutputPins[0].State = ~(chip.InputPins[0].State | chip.InputPins[1].State) & 1;
	}
}
