using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Graphics.World;
using DigitalLogicSimEvoMod.Simulation.Lcd;
using static DigitalLogicSimEvoMod.Projects.BuiltinChipCreator;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// LCD module with 2 lines of 16 characters (LCD1602A)
	public sealed class LcdChip : IBuiltinChip
	{
		public const int RotationIndex = 0; // saved data only (not part of simulation state): number of clockwise quarter turns. Omitted if zero

		// Offset of the ID of the data outputs from the ID of the data input with the same name
		public const int OutputID = 20;

		const int NumDataBits = 8;

		// ---- Pin indices ----
		// Note: order of the pins must match the order used in CreateDescription
		const int ContrastPin = 0;
		const int RegisterSelectPin = 1;
		const int ReadPin = 2;
		const int EnablePin = 3;
		const int FirstDataPin = 4;
		const int BacklightAnodePin = FirstDataPin + NumDataBits;
		const int BacklightCathodePin = BacklightAnodePin + 1;

		// ---- Internal state (stored after the state of the controller) ----
		const int EnableWasHigh = LcdController.EndIndex;
		const int LatchedRegisterSelect = EnableWasHigh + 1;
		const int LatchedRead = EnableWasHigh + 2;
		const int LatchedData = EnableWasHigh + 3;
		const int IsSecondNibble = EnableWasHigh + 4; // 4-bit interface only
		const int UpperNibble = EnableWasHigh + 5; // 4-bit interface only
		const int StateSize = EnableWasHigh + 6;

		public ChipType ChipType => ChipType.LCD_16x2;
		public string Name => "LCD 16x2";
		public string Summary => "Character display (LCD1602A)";

		// Pin names are from the datasheet, and pin IDs are the pin numbers of the module. The power pins are left out: 1 (VSS) and 2 (VDD).
		// Pins are either inputs or outputs in the simulation, so each of the bidirectional data pins is split into two (see IC74LS245Chip).
		// The outputs are disconnected unless the module is being read from, so both can safely be connected to the same bus.
		public ChipDescription CreateDescription()
		{
			PinDescription[] inputPins =
			[
				CreatePinDescription("VO", 3),
				CreatePinDescription("RS", 4),
				CreatePinDescription("RW", 5),
				CreatePinDescription("E", 6),
				CreatePinDescription("DB0", 7),
				CreatePinDescription("DB1", 8),
				CreatePinDescription("DB2", 9),
				CreatePinDescription("DB3", 10),
				CreatePinDescription("DB4", 11),
				CreatePinDescription("DB5", 12),
				CreatePinDescription("DB6", 13),
				CreatePinDescription("DB7", 14),
				CreatePinDescription("LED+", 15),
				CreatePinDescription("LED-", 16)
			];

			PinDescription[] outputPins = new PinDescription[NumDataBits];
			for (int i = 0; i < NumDataBits; i++)
			{
				PinDescription input = inputPins[FirstDataPin + i];
				outputPins[i] = CreatePinDescription(input.Name + " OUT", OutputID + input.ID);
			}

			DisplayDescription[] displays =
			[
				new()
				{
					Position = LcdModule.DisplayPosition,
					Scale = LcdModule.DisplaySize.x,
					SubChipID = -1
				}
			];

			return CreateBuiltinChipDescription(this, LcdModule.Size, LcdModule.DefaultColour, inputPins, outputPins, displays, NameDisplayLocation.Hidden);
		}

		public uint[] CreateInternalState(uint[] savedState)
		{
			uint[] state = new uint[StateSize];
			LcdController.Reset(state);
			return state;
		}

		public void Process(SimChip chip)
		{
			uint[] state = chip.InternalState;
			LcdController.Step(state);

			bool enabled = chip.InputPins[EnablePin].FirstBitHigh;

			if (enabled)
			{
				// Remember inputs, since these may already change in the same step in which enable goes low
				state[LatchedRegisterSelect] = chip.InputPins[RegisterSelectPin].State & 1;
				state[LatchedRead] = chip.InputPins[ReadPin].State & 1;
				state[LatchedData] = SimPin.ReadBits(chip.InputPins, FirstDataPin, NumDataBits);
			}
			else if (state[EnableWasHigh] != 0) OnEnableFallingEdge(state);

			state[EnableWasHigh] = enabled ? 1u : 0;

			if (enabled && state[LatchedRead] != 0) OutputData(chip);
			else SimPin.DisconnectAll(chip.OutputPins, 0, NumDataBits);
		}

		static void OnEnableFallingEdge(uint[] state)
		{
			uint data = state[LatchedData];

			if (!LcdController.IsEightBitInterface(state))
			{
				// Only DB4 to DB7 are used: the upper four bits are transferred first, followed by the lower four bits
				uint nibble = data >> 4;
				bool isSecond = state[IsSecondNibble] != 0;
				state[IsSecondNibble] = isSecond ? 0u : 1;

				if (!isSecond)
				{
					state[UpperNibble] = nibble;
					return;
				}

				data = (state[UpperNibble] << 4) | nibble;
			}

			bool isData = state[LatchedRegisterSelect] != 0;

			if (state[LatchedRead] != 0)
			{
				if (isData) LcdController.OnDataReadCompleted(state);
			}
			else if (isData) LcdController.WriteData(state, data);
			else LcdController.ExecuteInstruction(state, data);
		}

		static void OutputData(SimChip chip)
		{
			uint[] state = chip.InternalState;
			uint value = state[LatchedRegisterSelect] != 0 ? LcdController.ReadData(state) : LcdController.ReadBusyFlagAndAddress(state);

			if (LcdController.IsEightBitInterface(state))
			{
				SimPin.WriteBits(chip.OutputPins, 0, NumDataBits, value);
				return;
			}

			uint nibble = state[IsSecondNibble] != 0 ? value : value >> 4;
			SimPin.DisconnectAll(chip.OutputPins, 0, 4);
			SimPin.WriteBits(chip.OutputPins, 4, 4, nibble);
		}

		// Contrast is highest with VO at 0 V, and characters can't be seen at all at 5 V (if not connected, it's assumed to be set correctly)
		public static bool HasContrast(SimChip chip) => !chip.InputPins[ContrastPin].FirstBitHigh;

		public static bool IsBacklightOn(SimChip chip)
		{
			bool cathodeLow = PinState.GetBitTristatedValue(chip.InputPins[BacklightCathodePin].State, 0) == PinState.LogicLow;
			return chip.InputPins[BacklightAnodePin].FirstBitHigh && cathodeLow;
		}
	}
}
