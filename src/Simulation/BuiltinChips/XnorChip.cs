using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class XnorChip() : LogicGateChip(ChipType.Xnor, "XNOR", new(0.68f, 0.09f, 0.38f))
	{
		public override void Process(SimChip chip) => chip.OutputPins[0].State = ~(chip.InputPins[0].State ^ chip.InputPins[1].State) & 1;
	}
}
