using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Graphics.World;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Supply voltage (VCC) or ground (GND). Has a constant output, which both digital chips and electrical components can be connected to
	public sealed class PowerChip(ChipType chipType, string name, string summary, uint outputState) : IBuiltinChip
	{
		public const int RotationIndex = 0; // saved data only (also applies to LEDs): number of clockwise quarter turns. Omitted if zero

		public ChipType ChipType => chipType;
		public string Name => name;
		public string Summary => summary;

		public ChipDescription CreateDescription()
		{
			Color col = new(0.13f, 0.13f, 0.15f);
			PinDescription[] outputPins = [CreatePinDescription(name, 0)];

			return CreateBuiltinChipDescription(this, PowerSymbol.Size, col, null, outputPins);
		}

		public uint[] CreateInternalState(uint[] savedState) => [];

		public void Process(SimChip chip) => chip.OutputPins[0].State = outputState;
	}
}
