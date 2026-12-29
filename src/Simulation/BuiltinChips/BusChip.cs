using System;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Engine;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Bus origin (of any bit count): passes its input on to the output
	public sealed class BusChip(ChipType chipType, PinBitCount bitCount) : IBuiltinChip
	{
		public static readonly Color Colour = new(0.1f, 0.1f, 0.1f);

		public ChipType ChipType => chipType;
		public string Name => GetName(bitCount);

		public ChipDescription CreateDescription()
		{
			PinDescription[] inputs = [CreatePinDescription(Name + " (Hidden)", 0, bitCount)];
			PinDescription[] outputs = [CreatePinDescription(Name, 1, bitCount)];

			return CreateBuiltinChipDescription(this, GetSize(bitCount), Colour, inputs, outputs, null, NameDisplayLocation.Hidden);
		}

		public void Process(SimChip chip)
		{
			PinState.Set(out chip.OutputPins[0].State, chip.InputPins[0].State);
		}

		public static string GetName(PinBitCount bitCount) => $"BUS-{(int)bitCount}";

		public static Vector2 GetSize(PinBitCount bitCount)
		{
			return bitCount switch
			{
				PinBitCount.Bit1 => new Vector2(GridSize * 2, GridSize * 2),
				PinBitCount.Bit4 => new Vector2(GridSize * 2, GridSize * 3),
				PinBitCount.Bit8 => new Vector2(GridSize * 2, GridSize * 4),
				_ => throw new NotSupportedException("Bus bit count not implemented")
			};
		}
	}
}
