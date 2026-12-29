using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Simulation.Electrical;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Light-emitting diode, which lights up depending on the current flowing from its anode to its cathode
	// (see LedModel for its characteristics, and Circuit for the simulation)
	public sealed class LedChip(ChipType chipType, string name, string summary, LedModel model, Color colour) : IBuiltinChip
	{
		// Layout of internal state
		public const int VoltagesIndex = 0; // anode, cathode
		public const int CurrentIndex = 2;
		public const int DamagedIndex = 3; // zero, or otherwise a combination of the flags below
		public const int DamageVoltageIndex = 4; // from anode to cathode, at the moment it was damaged
		public const int DamageCurrentIndex = 5;
		const int internalStateLength = 6;

		// Limiting values which have been exceeded
		public const uint CurrentExceeded = 1;
		public const uint PowerExceeded = 2;

		public ChipType ChipType => chipType;
		public string Name => name;
		public string Summary => summary;
		public LedModel Model => model;

		public ChipDescription CreateDescription()
		{
			Vector2 size = new(CalculateGridSnappedWidth(GridSize * 10), GridSize * 5);

			PinDescription[] inputPins = [CreatePinDescription("ANODE (+)", 0)];
			PinDescription[] outputPins = [CreatePinDescription("CATHODE (-)", 1)];

			return CreateBuiltinChipDescription(this, size, colour, inputPins, outputPins);
		}

		public uint[] CreateInternalState(uint[] savedState) => new uint[internalStateLength];

		// Nothing to do, since the output states are set by the circuit simulation
		public void Process(SimChip chip) { }
	}
}
