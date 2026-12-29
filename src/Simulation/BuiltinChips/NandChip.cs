using DLS.Description;

namespace DLS.Simulation
{
	public sealed class NandChip() : LogicGateChip(ChipType.Nand, "NAND", new(0.73f, 0.26f, 0.26f))
	{
		public override void Process(SimChip chip) => chip.OutputPins[0].State = ~(chip.InputPins[0].State & chip.InputPins[1].State) & 1;
	}
}
