using System;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Simulation.BuiltinChips;

namespace DigitalLogicSimEvoMod.Description.Helpers
{
	public static class ChipTypeHelper
	{
		public static string GetName(ChipType type) => BuiltinChipRegistry.Get(type).Name;

		public static string GetSummary(ChipType type) => type == ChipType.Custom ? null : BuiltinChipRegistry.Get(type).Summary;

		public static bool IsBusType(ChipType type) => IsBusOriginType(type) || IsBusTerminusType(type);

		public static bool IsBusOriginType(ChipType type) => type is ChipType.Bus_1Bit or ChipType.Bus_4Bit or ChipType.Bus_8Bit;

		public static bool IsBusTerminusType(ChipType type) => type is ChipType.BusTerminus_1Bit or ChipType.BusTerminus_4Bit or ChipType.BusTerminus_8Bit;

		// (as opposed to the LED display, which simply shows the state of its input pin)
		public static bool IsElectricalLedType(ChipType type) => type is ChipType.LED_Red or ChipType.LED_Green or ChipType.LED_Blue or ChipType.LED_Yellow;

		public static bool IsLogicGateType(ChipType type) => type is ChipType.Nand or ChipType.And or ChipType.Or or ChipType.Not or ChipType.Nor or ChipType.Xor or ChipType.Xnor;

		// Chips from the basic category, as well as the transistor and the LEDs
		public static bool HasPinLabelsOption(ChipType type) =>
			IsLogicGateType(type) || IsElectricalLedType(type) ||
			type is ChipType.Clock or ChipType.Pulse or ChipType.Key or ChipType.TriStateBuffer or ChipType.BC547;

		public static bool IsRomType(ChipType type) => type == ChipType.Rom_256x16;

		public static ChipType GetCorrespondingBusTerminusType(ChipType type)
		{
			return type switch
			{
				ChipType.Bus_1Bit => ChipType.BusTerminus_1Bit,
				ChipType.Bus_4Bit => ChipType.BusTerminus_4Bit,
				ChipType.Bus_8Bit => ChipType.BusTerminus_8Bit,
				_ => throw new NotSupportedException("No corresponding bus terminus found for type: " + type)
			};
		}

		public static ChipType GetPinType(bool isInput, PinBitCount numBits)
		{
			if (isInput)
			{
				return numBits switch
				{
					PinBitCount.Bit1 => ChipType.In_1Bit,
					PinBitCount.Bit4 => ChipType.In_4Bit,
					PinBitCount.Bit8 => ChipType.In_8Bit,
					_ => throw new NotSupportedException("No input pin type found for bitcount: " + numBits)
				};
			}

			return numBits switch
			{
				PinBitCount.Bit1 => ChipType.Out_1Bit,
				PinBitCount.Bit4 => ChipType.Out_4Bit,
				PinBitCount.Bit8 => ChipType.Out_8Bit,
				_ => throw new NotSupportedException("No output pin type found for bitcount: " + numBits)
			};
		}

		public static (bool isInput, bool isOutput, PinBitCount numBits) IsInputOrOutputPin(ChipType type)
		{
			return type switch
			{
				ChipType.In_1Bit => (true, false, PinBitCount.Bit1),
				ChipType.Out_1Bit => (false, true, PinBitCount.Bit1),
				ChipType.In_4Bit => (true, false, PinBitCount.Bit4),
				ChipType.Out_4Bit => (false, true, PinBitCount.Bit4),
				ChipType.In_8Bit => (true, false, PinBitCount.Bit8),
				ChipType.Out_8Bit => (false, true, PinBitCount.Bit8),
				_ => (false, false, PinBitCount.Bit1)
			};
		}
	}
}