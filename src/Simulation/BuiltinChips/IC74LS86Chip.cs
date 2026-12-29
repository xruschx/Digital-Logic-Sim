using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Four 2-input XOR gates
	public sealed class IC74LS86Chip : QuadGateChip
	{
		public override ChipType ChipType => ChipType.IC_74LS86;
		public override string Name => "74LS86";
		public override string Summary => "Quad XOR gate";

		protected override uint CalculateGate(uint a, uint b) => a ^ b;
	}
}
