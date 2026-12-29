using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Engine;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class DisplayLEDChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.DisplayLED;
		public string Name => "LED";
		public int NumPlayerSetValues => 1; // colour

		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("IN", 0)
			];

			float height = SubChipInstance.MinChipHeightForPins(inputPins, null);
			float width = height;
			float displayWidth = height - GridSize * 0.5f;

			Color col = new(0.1f, 0.1f, 0.1f);
			Vector2 size = new(width, height);

			DisplayDescription[] displays =
			[
				new()
				{
					Position = Vector2.zero,
					Scale = displayWidth,
					SubChipID = -1
				}
			];

			return CreateBuiltinChipDescription(this, size, col, inputPins, null, displays, NameDisplayLocation.Hidden);
		}

		public void Process(SimChip chip)
		{
			// Nothing to simulate (only displays the state of its input pins)
		}
	}
}
