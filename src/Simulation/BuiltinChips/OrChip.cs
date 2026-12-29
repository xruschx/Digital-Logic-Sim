using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class OrChip() : LogicGateChip(ChipType.Or, "OR", new(0.05f, 0.53f, 0.63f))
	{
		public override void Process(SimChip chip) => chip.OutputPins[0].State = (chip.InputPins[0].State | chip.InputPins[1].State) & 1;
	}
}
