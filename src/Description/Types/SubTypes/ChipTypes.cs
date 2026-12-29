namespace DigitalLogicSimEvoMod.Description.Types.SubTypes
{
	public enum ChipType
	{
		Custom,

		// ---- Basic Chips ----
		Nand,
		TriStateBuffer,
		Clock,
		Pulse,

		// ---- Memory ----
		dev_Ram_8Bit,
		Rom_256x16,

		// ---- Displays ----
		SevenSegmentDisplay,
		DisplayRGB,
		DisplayDot,
		DisplayLED,

		// ---- Merge / Split ----
		Merge_1To4Bit,
		Merge_1To8Bit,
		Merge_4To8Bit,
		Split_4To1Bit,
		Split_8To4Bit,
		Split_8To1Bit,

		// ---- In / Out Pins ----
		In_1Bit,
		In_4Bit,
		In_8Bit,
		Out_1Bit,
		Out_4Bit,
		Out_8Bit,

		Key,

		// ---- Buses ----
		Bus_1Bit,
		BusTerminus_1Bit,
		Bus_4Bit,
		BusTerminus_4Bit,
		Bus_8Bit,
		BusTerminus_8Bit,

		// ---- Audio ----
		Buzzer,

		// ---- Integrated Circuits (74 series) ----
		IC_74LS173,
		IC_74LS181,
		IC_74LS00,
		IC_74LS04,
		IC_74LS08,
		IC_74LS32,
		IC_74LS86,
		IC_74LS107,
		IC_74LS138,
		IC_74LS139,
		IC_74LS157,
		IC_74LS161,
		IC_74189,
		IC_74LS245,
		IC_74LS273,

		// ---- Electrical Components ----
		BC547,
		Resistor,
		VCC,
		GND,

		// ---- Display Modules ----
		LCD_16x2,

		// ---- Light-Emitting Diodes (electrical components) ----
		LED_Red,
		LED_Green,
		LED_Blue,
		LED_Yellow,

		// ---- Logic Gates (see also: Nand) ----
		And,
		Or,
		Not,
		Nor,
		Xor,
		Xnor
	}
}