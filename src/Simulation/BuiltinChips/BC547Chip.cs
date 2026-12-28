using DLS.Description;
using DLS.Graphics;
using DLS.Simulation.Electrical;
using Seb.Engine;
using static DLS.DigitalLogicSim.BuiltinChipCreator;

namespace DLS.Simulation
{
	// NPN transistor (see BC547Model for its characteristics, and Circuit for the simulation)
	public sealed class BC547Chip : IBuiltinChip
	{
		public const int EmitterPinID = 1;
		public const int BasePinID = 2;
		public const int CollectorPinID = 3;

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

			PinDescription[] inputPins = [CreatePinDescription("BASE", BasePinID)];
			PinDescription[] outputPins = [CreatePinDescription("COLLECTOR", CollectorPinID), CreatePinDescription("EMITTER", EmitterPinID)];

			return CreateBuiltinChipDescription(this, TransistorSymbol.Size, col, inputPins, outputPins);
		}

		public uint[] CreateInternalState(uint[] savedState) => new uint[internalStateLength];

		// Nothing to do, since the output states are set by the circuit simulation
		public void Process(SimChip chip) { }
	}
}
