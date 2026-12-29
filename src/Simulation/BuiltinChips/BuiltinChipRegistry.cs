using System;
using System.Collections.Generic;
using System.Linq;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Simulation.Electrical;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// List of all built-in chips
	public static class BuiltinChipRegistry
	{
		public static readonly IBuiltinChip[] All =
		[
			// ---- I/O Pins ----
			new InputOutputPinChip(ChipType.In_1Bit, true, PinBitCount.Bit1),
			new InputOutputPinChip(ChipType.Out_1Bit, false, PinBitCount.Bit1),
			new InputOutputPinChip(ChipType.In_4Bit, true, PinBitCount.Bit4),
			new InputOutputPinChip(ChipType.Out_4Bit, false, PinBitCount.Bit4),
			new InputOutputPinChip(ChipType.In_8Bit, true, PinBitCount.Bit8),
			new InputOutputPinChip(ChipType.Out_8Bit, false, PinBitCount.Bit8),
			new KeyChip(),
			// ---- Basic Chips ----
			new NandChip(),
			new AndChip(),
			new OrChip(),
			new NotChip(),
			new NorChip(),
			new XorChip(),
			new XnorChip(),
			new TriStateBufferChip(),
			new ClockChip(),
			new PulseChip(),
			// ---- Memory ----
			new Ram8BitChip(),
			new Rom256x16Chip(),
			// ---- Merge / Split ----
			new Split4To1BitChip(),
			new Split8To4BitChip(),
			new Split8To1BitChip(),
			new Merge1To8BitChip(),
			new Merge1To4BitChip(),
			new Merge4To8BitChip(),
			// ---- Displays ----
			new SevenSegmentDisplayChip(),
			new DisplayRGBChip(),
			new DisplayDotChip(),
			new DisplayLEDChip(),
			new LcdChip(),
			// ---- Buses ----
			new BusChip(ChipType.Bus_1Bit, PinBitCount.Bit1),
			new BusTerminusChip(ChipType.BusTerminus_1Bit, PinBitCount.Bit1),
			new BusChip(ChipType.Bus_4Bit, PinBitCount.Bit4),
			new BusTerminusChip(ChipType.BusTerminus_4Bit, PinBitCount.Bit4),
			new BusChip(ChipType.Bus_8Bit, PinBitCount.Bit8),
			new BusTerminusChip(ChipType.BusTerminus_8Bit, PinBitCount.Bit8),
			// ---- Audio ----
			new BuzzerChip(),
			// ---- Integrated Circuits (74 series) ----
			new IC74LS00Chip(),
			new IC74LS04Chip(),
			new IC74LS08Chip(),
			new IC74LS32Chip(),
			new IC74LS86Chip(),
			new IC74LS107Chip(),
			new IC74LS138Chip(),
			new IC74LS139Chip(),
			new IC74LS157Chip(),
			new IC74LS161Chip(),
			new IC74LS173Chip(),
			new IC74LS181Chip(),
			new IC74189Chip(),
			new IC74LS245Chip(),
			new IC74LS273Chip(),
			// ---- Electrical Components ----
			new BC547Chip(),
			new ResistorChip(),
			new PowerChip(ChipType.VCC, "VCC", "Supply voltage (5 [V])", PinState.LogicHigh),
			new PowerChip(ChipType.GND, "GND", "Ground (0 [V])", PinState.LogicLow),
			new LedChip(ChipType.LED_Red, "LED RED", "LED (2.1 [V], max. 30 [mA])", LedModel.Red, new Color(1f, 0.16f, 0.12f)),
			new LedChip(ChipType.LED_Green, "LED GREEN", "LED (3.1 [V], max. 30 [mA])", LedModel.Green, new Color(0.15f, 0.95f, 0.3f)),
			new LedChip(ChipType.LED_Blue, "LED BLUE", "LED (3.0 [V], max. 30 [mA])", LedModel.Blue, new Color(0.15f, 0.45f, 1f)),
			new LedChip(ChipType.LED_Yellow, "LED YELLOW", "LED (2.2 [V], max. 30 [mA])", LedModel.Yellow, new Color(1f, 0.82f, 0.1f))
		];

		static readonly Dictionary<ChipType, IBuiltinChip> chipsByType = All.ToDictionary(chip => chip.ChipType);

		public static IBuiltinChip Get(ChipType type)
		{
			if (chipsByType.TryGetValue(type, out IBuiltinChip chip)) return chip;
			throw new NotImplementedException($"Chip type {type} is not registered in {nameof(BuiltinChipRegistry)}");
		}
	}
}
