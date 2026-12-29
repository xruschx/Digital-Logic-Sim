using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Four 2-input NAND gates
	public sealed class IC74LS00Chip : QuadGateChip
	{
		public override ChipType ChipType => ChipType.IC_74LS00;
		public override string Name => "74LS00";
		public override string Summary => "Quad NAND gate";

		protected override uint CalculateGate(uint a, uint b) => (a & b) ^ 1;
	}
}
