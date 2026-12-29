using DLS.Description.Types;
using DLS.Description.Types.SubTypes;
using DLS.DigitalLogicSimEvoMod.Elements;
using DLS.Engine;
using static DLS.DigitalLogicSimEvoMod.Project.BuiltinChipCreator;
using static DLS.Graphics.DrawSettings;

namespace DLS.Simulation.BuiltinChips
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
