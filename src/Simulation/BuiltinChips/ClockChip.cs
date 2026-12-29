using DLS.Description.Types;
using DLS.Description.Types.SubTypes;
using DLS.DigitalLogicSimEvoMod.Helpers;
using DLS.Engine;
using static DLS.DigitalLogicSimEvoMod.Project.BuiltinChipCreator;
using static DLS.Graphics.DrawSettings;

namespace DLS.Simulation.BuiltinChips
{
	public sealed class ClockChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.Clock;
		public string Name => "CLOCK";

		public ChipDescription CreateDescription()
		{
			Vector2 size = new(GridHelper.SnapToGrid(1), GridSize * 3);
			Color col = new(0.1f, 0.1f, 0.1f);
			PinDescription[] outputPins = [CreatePinDescription("CLK", 0)];

			return CreateBuiltinChipDescription(this, size, col, null, outputPins);
		}

		public void Process(SimChip chip)
		{
			bool high = Simulator.stepsPerClockTransition != 0 && ((Simulator.simulationFrame / Simulator.stepsPerClockTransition) & 1) == 0;
			PinState.Set(ref chip.OutputPins[0].State, high ? PinState.LogicHigh : PinState.LogicLow);
		}
	}
}
