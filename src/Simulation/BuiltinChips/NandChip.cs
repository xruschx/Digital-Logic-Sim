using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class NandChip() : LogicGateChip(ChipType.Nand, "NAND", new(45 / 255f, 99 / 255f, 215 / 255f))
	{
		public override void Process(SimChip chip) => chip.OutputPins[0].State = ~(chip.InputPins[0].State & chip.InputPins[1].State) & 1;
	}
}
