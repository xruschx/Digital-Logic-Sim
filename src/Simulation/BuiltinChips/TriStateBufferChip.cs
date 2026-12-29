using DLS.Description.Types;
using DLS.Description.Types.SubTypes;
using DLS.Engine;
using static DLS.DigitalLogicSimEvoMod.Project.BuiltinChipCreator;
using static DLS.Graphics.DrawSettings;

namespace DLS.Simulation.BuiltinChips
{
	public sealed class TriStateBufferChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.TriStateBuffer;
		public string Name => "3-STATE BUFFER";

		public ChipDescription CreateDescription()
		{
			Color col = new(0.1f, 0.1f, 0.1f);
			Vector2 size = new(CalculateGridSnappedWidth(1.5f), GridSize * 5);

			PinDescription[] inputPins = [CreatePinDescription("IN", 0), CreatePinDescription("ENABLE", 1)];
			PinDescription[] outputPins = [CreatePinDescription("OUT", 2)];

			return CreateBuiltinChipDescription(this, size, col, inputPins, outputPins);
		}

		public void Process(SimChip chip)
		{
			SimPin dataPin = chip.InputPins[0];
			SimPin enablePin = chip.InputPins[1];
			SimPin outputPin = chip.OutputPins[0];

			if (PinState.FirstBitHigh(enablePin.State)) outputPin.State = dataPin.State;
			else PinState.SetAllDisconnected(ref outputPin.State);
		}
	}
}
