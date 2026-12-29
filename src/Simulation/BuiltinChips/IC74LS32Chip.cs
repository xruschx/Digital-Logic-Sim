using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Four 2-input OR gates
	public sealed class IC74LS32Chip : QuadGateChip
	{
		public override ChipType ChipType => ChipType.IC_74LS32;
		public override string Name => "74LS32";
		public override string Summary => "Quad OR gate";

		protected override uint CalculateGate(uint a, uint b) => a | b;
	}
}
