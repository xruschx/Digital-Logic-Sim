using DLS.Description;
using Seb.Engine;
using static DLS.DigitalLogicSim.BuiltinChipCreator;
using static DLS.Graphics.DrawSettings;

namespace DLS.Simulation
{
	public sealed class NandChip : IBuiltinChip
	{
		public ChipType ChipType => ChipType.Nand;
		public string Name => "NAND";

		public ChipDescription CreateDescription()
		{
			Color col = new(0.73f, 0.26f, 0.26f);
			Vector2 size = new(CalculateGridSnappedWidth(GridSize * 8), GridSize * 4);

			PinDescription[] inputPins = [CreatePinDescription("IN B", 0), CreatePinDescription("IN A", 1)];
			PinDescription[] outputPins = [CreatePinDescription("OUT", 2)];

			return CreateBuiltinChipDescription(this, size, col, inputPins, outputPins);
		}

		public void Process(SimChip chip)
		{
			uint nandOp = 1 ^ (chip.InputPins[0].State & chip.InputPins[1].State);
			chip.OutputPins[0].State = (ushort)(nandOp & 1);
		}
	}
}
