using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Engine;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class KeyChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.Key;
		public string Name => "KEY";
		public int NumPlayerSetValues => 1; // key binding

		public ChipDescription CreateDescription()
		{
			Color col = new(0.1f, 0.1f, 0.1f);
			Vector2 size = new Vector2(GridSize, GridSize) * 3;

			PinDescription[] outputPins = [CreatePinDescription("OUT", 0)];

			return CreateBuiltinChipDescription(this, size, col, null, outputPins, null, NameDisplayLocation.Hidden);
		}

		public void Process(SimChip chip)
		{
			bool isHeld = SimKeyboardHelper.KeyIsHeld((char)chip.InternalState[0]);
			chip.OutputPins[0].State = isHeld ? PinState.LogicHigh : PinState.LogicLow;
		}
	}
}
