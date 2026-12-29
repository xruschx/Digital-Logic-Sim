using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class AndChip() : LogicGateChip(ChipType.And, "AND", new(0.13f, 0.36f, 0.75f))
	{
		public override void Process(SimChip chip) => chip.OutputPins[0].State = chip.InputPins[0].State & chip.InputPins[1].State & 1;
	}
}
