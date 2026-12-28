using DLS.Description;
using DLS.Simulation.Electrical;
using Seb.Engine;
using static DLS.DigitalLogicSim.BuiltinChipCreator;
using static DLS.Graphics.DrawSettings;

namespace DLS.Simulation
{
	// NPN transistor (see BC547Model for its characteristics, and Circuit for the simulation)
	public sealed class BC547Chip : IBuiltinChip
	{
		// Layout of internal state
		public const int VoltagesIndex = 0; // base, collector, emitter
		public const int CurrentsIndex = 3; // base, collector
		public const int DamagedIndex = 5;
		const int internalStateLength = 6;

		public ChipType ChipType => ChipType.BC547;
		public string Name => "BC547";
		public string Summary => "NPN transistor";

		public ChipDescription CreateDescription()
		{
			Color col = new(0.13f, 0.13f, 0.15f);
			Vector2 size = new(CalculateGridSnappedWidth(GridSize * 8), GridSize * 4);

			PinDescription[] inputPins = [CreatePinDescription("BASE", 2)];
			PinDescription[] outputPins = [CreatePinDescription("COLLECTOR", 3), CreatePinDescription("EMITTER", 1)];

			return CreateBuiltinChipDescription(this, size, col, inputPins, outputPins);
		}

		public uint[] CreateInternalState(uint[] savedState) => new uint[internalStateLength];

		// Nothing to do, since the output states are set by the circuit simulation
		public void Process(SimChip chip) { }
	}
}
