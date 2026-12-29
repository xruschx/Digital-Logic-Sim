using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Engine;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Gate with a single output, displayed as its circuit symbol (see LogicGateSymbol)
	public abstract class LogicGateChip(ChipType chipType, string name, Color colour, bool hasSingleInput = false) : IBuiltinChip
	{
		public ChipType ChipType => chipType;
		public string Name => name;

		public ChipDescription CreateDescription()
		{
			Vector2 size = new(CalculateGridSnappedWidth(GridSize * 10), GridSize * 6);

			PinDescription[] inputPins = hasSingleInput ? [CreatePinDescription("A", 0)] : [CreatePinDescription("A", 0), CreatePinDescription("B", 1)];
			PinDescription[] outputPins = [CreatePinDescription("Y", 2)];

			return CreateBuiltinChipDescription(this, size, colour, inputPins, outputPins);
		}

		public abstract void Process(SimChip chip);
	}
}
