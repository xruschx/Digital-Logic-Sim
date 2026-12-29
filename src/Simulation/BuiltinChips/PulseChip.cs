using DLS.Description.Types;
using DLS.Description.Types.SubTypes;
using DLS.DigitalLogicSimEvoMod.Helpers;
using DLS.Engine;
using static DLS.DigitalLogicSimEvoMod.Project.BuiltinChipCreator;
using static DLS.Graphics.DrawSettings;

namespace DLS.Simulation.BuiltinChips
{
	public sealed class PulseChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.Pulse;
		public string Name => "PULSE";
		public int NumPlayerSetValues => 1; // pulse width

		public ChipDescription CreateDescription()
		{
			Vector2 size = new(GridHelper.SnapToGrid(1), GridSize * 3);
			Color col = new(0.1f, 0.1f, 0.1f);
			PinDescription[] inputPins = [CreatePinDescription("IN", 0)];
			PinDescription[] outputPins = [CreatePinDescription("PULSE", 1)];

			return CreateBuiltinChipDescription(this, size, col, inputPins, outputPins);
		}

		public void Process(SimChip chip)
		{
			const int pulseDurationIndex = 0;
			const int pulseTicksRemainingIndex = 1;
			const int pulseInputOldIndex = 2;

			uint inputState = chip.InputPins[0].State;
			bool pulseInputHigh = PinState.FirstBitHigh(inputState);
			uint pulseTicksRemaining = chip.InternalState[pulseTicksRemainingIndex];

			if (pulseTicksRemaining == 0)
			{
				bool isRisingEdge = pulseInputHigh && chip.InternalState[pulseInputOldIndex] == 0;
				if (isRisingEdge)
				{
					pulseTicksRemaining = chip.InternalState[pulseDurationIndex];
					chip.InternalState[pulseTicksRemainingIndex] = pulseTicksRemaining;
				}
			}

			uint outputState = PinState.LogicLow;
			if (pulseTicksRemaining > 0)
			{
				chip.InternalState[1]--;
				outputState = PinState.LogicHigh;
			}
			else if (PinState.GetTristateFlags(inputState) != 0)
			{
				PinState.SetAllDisconnected(ref outputState);
			}

			chip.OutputPins[0].State = outputState;
			chip.InternalState[pulseInputOldIndex] = pulseInputHigh ? 1u : 0;
		}
	}
}
