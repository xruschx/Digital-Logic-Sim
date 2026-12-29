using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Four 2-input AND gates
	public sealed class IC74LS08Chip : QuadGateChip
	{
		public override ChipType ChipType => ChipType.IC_74LS08;
		public override string Name => "74LS08";
		public override string Summary => "Quad AND gate";

		protected override uint CalculateGate(uint a, uint b) => a & b;
	}
}
