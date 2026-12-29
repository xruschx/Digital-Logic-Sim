using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Engine;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	public sealed class BuzzerChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.Buzzer;
		public string Name => "BUZZER";

		public ChipDescription CreateDescription()
		{
			Color col = new(0, 0, 0);

			PinDescription[] inputPins =
			[
				CreatePinDescription("PITCH", 1, PinBitCount.Bit8),
				CreatePinDescription("VOLUME", 0, PinBitCount.Bit4),
			];

			float height = SubChipInstance.MinChipHeightForPins(inputPins, null);
			Vector2 size = new(CalculateGridSnappedWidth(GridSize * 9), height);

			return CreateBuiltinChipDescription(this, size, col, inputPins, null);
		}

		public void Process(SimChip chip)
		{
			int freqIndex = PinState.GetBitStates(chip.InputPins[0].State);
			int volumeIndex = PinState.GetBitStates(chip.InputPins[1].State);
			Simulator.audioState.RegisterNote(freqIndex, (uint)volumeIndex);
		}
	}
}
