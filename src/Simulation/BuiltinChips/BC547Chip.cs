using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Graphics.World;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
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
		public const int DamagedIndex = 5; // zero, or otherwise a combination of the flags below
		public const int DamageVoltagesIndex = 6; // VBE, VCE at the moment it was damaged
		public const int DamageCurrentsIndex = 8; // base, collector at the moment it was damaged
		const int internalStateLength = 10;

		// Limiting values which have been exceeded. (Note: a value of 1 can occur in older save states, where the cause wasn't stored)
		public const uint CollectorCurrentExceeded = 2;
		public const uint BaseCurrentExceeded = 4;
		public const uint PowerExceeded = 8;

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
