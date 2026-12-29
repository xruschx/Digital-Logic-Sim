using DLS.Description.Types.SubTypes;

namespace DLS.Simulation.BuiltinChips
{
	public sealed class XorChip() : LogicGateChip(ChipType.Xor, "XOR", new(0.35f, 0.31f, 0.72f))
	{
		public override void Process(SimChip chip) => chip.OutputPins[0].State = (chip.InputPins[0].State ^ chip.InputPins[1].State) & 1;
	}
}
