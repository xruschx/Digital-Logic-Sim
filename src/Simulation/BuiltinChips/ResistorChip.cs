using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Engine;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Resistor with a resistance chosen by the player (see Circuit for the simulation)
	public sealed class ResistorChip : IBuiltinChip
	{
		public const uint DefaultResistance = 1000; // ohms
		public const uint MaxResistance = 10_000_000;

		// Layout of internal state
		public const int ResistanceIndex = 0;
		public const int RotationIndex = 1; // saved data only (not part of simulation state): number of clockwise quarter turns. Omitted if zero
		public const int VoltagesIndex = 1; // one for each end
		const int internalStateLength = 3;

		public ChipType ChipType => ChipType.Resistor;
		public string Name => "RESISTOR";
		public string Summary => "Resistor (1 to 10M [ohm])";
		public int NumPlayerSetValues => 1; // resistance

		public ChipDescription CreateDescription()
		{
			Color col = new(0.76f, 0.62f, 0.42f);
			Vector2 size = new(CalculateGridSnappedWidth(GridSize * 10), GridSize * 2);

			PinDescription[] inputPins = [CreatePinDescription("A", 0)];
			PinDescription[] outputPins = [CreatePinDescription("B", 1)];

			return CreateBuiltinChipDescription(this, size, col, inputPins, outputPins);
		}

		public uint[] CreateInternalState(uint[] savedState)
		{
			uint[] state = new uint[internalStateLength];
			state[ResistanceIndex] = savedState is { Length: > 0 } ? savedState[ResistanceIndex] : DefaultResistance;
			return state;
		}

		// Nothing to do, since the output states are set by the circuit simulation
		public void Process(SimChip chip) { }
	}
}
