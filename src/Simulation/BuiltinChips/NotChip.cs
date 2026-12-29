using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class NotChip() : LogicGateChip(ChipType.Not, "NOT", new(0.38f, 0.63f, 0.13f), hasSingleInput: true)
	{
		public override void Process(SimChip chip) => chip.OutputPins[0].State = ~chip.InputPins[0].State & 1;
	}
}
