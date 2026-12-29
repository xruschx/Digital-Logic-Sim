using System;

namespace DigitalLogicSimEvoMod.Simulation.Lcd
{
	// Controller of the LCD module (HD44780 or equivalent): executes the instructions from section 11 of the datasheet.
	// All data is stored in the internal state of the chip.
	public static class LcdController
	{
		public const int NumLines = 2;
		public const int NumColumns = 16;
		public const int DotsPerRow = 5;
		public const int RowsPerCharacter = 8;

		// ---- Layout of internal state ----
		const int DisplayRamSize = 80;
		const int CharacterRamSize = 64;

		const int DisplayRam = 0;
		const int CharacterRam = DisplayRam + DisplayRamSize;
		const int AddressCounter = CharacterRam + CharacterRamSize;
		const int UseCharacterRam = AddressCounter + 1; // does the address counter refer to character ram (CGRAM), or display ram (DDRAM)?
		const int DisplayShift = AddressCounter + 2;
		const int Increment = AddressCounter + 3; // I/D
		const int ShiftOnWrite = AddressCounter + 4; // SH
		const int DisplayOn = AddressCounter + 5; // D
		const int CursorOn = AddressCounter + 6; // C
		const int BlinkOn = AddressCounter + 7; // B
		const int EightBitInterface = AddressCounter + 8; // DL
		const int TwoLines = AddressCounter + 9; // N
		const int LargeFont = AddressCounter + 10; // F
		const int BusySteps = AddressCounter + 11;
		const int StateSize = AddressCounter + 12;

		// First index which can be used by the chip for its own data
		public const int EndIndex = StateSize;

		// ---- Addresses ----
		const uint SecondLineAddress = 0x40;
		const uint LineLength = DisplayRamSize / 2;
		const uint BlankCharacter = 0x20;

		// ---- Execution times ----
		// One simulation step corresponds to this much time. The regular instructions are therefore always completed before
		// the next one can be received, but it's necessary to wait (or check the busy flag) after clear display and return home.
		const int MicrosecondsPerStep = 40;
		const int ExecutionTime = 39;
		const int ExecutionTimeRam = 43;
		const int ExecutionTimeClearOrHome = 1530;

		// State after the internal reset on power up: display off, 8-bit interface, one line, 5x8 dots, increment without shift
		public static void Reset(uint[] state)
		{
			Array.Clear(state, 0, StateSize);
			Array.Fill(state, BlankCharacter, DisplayRam, DisplayRamSize);
			state[Increment] = 1;
			state[EightBitInterface] = 1;
		}

		public static bool IsEightBitInterface(uint[] state) => state[EightBitInterface] != 0;

		static bool IsBusy(uint[] state) => state[BusySteps] != 0;

		// Must be called at the start of each simulation step
		public static void Step(uint[] state)
		{
			if (state[BusySteps] > 0) state[BusySteps]--;
		}

		static void SetBusy(uint[] state, int microseconds)
		{
			state[BusySteps] = (uint)((microseconds + MicrosecondsPerStep - 1) / MicrosecondsPerStep);
		}

		// ---- Read ----

		public static uint ReadBusyFlagAndAddress(uint[] state) => (IsBusy(state) ? 0x80u : 0) | state[AddressCounter];

		public static uint ReadData(uint[] state) => state[GetRamIndex(state)];

		public static void OnDataReadCompleted(uint[] state)
		{
			if (IsBusy(state)) return;
			MoveAddressCounter(state, state[Increment] != 0);
			SetBusy(state, ExecutionTimeRam);
		}

		// ---- Write ----

		public static void WriteData(uint[] state, uint data)
		{
			if (IsBusy(state)) return;

			state[GetRamIndex(state)] = data;

			bool increment = state[Increment] != 0;
			MoveAddressCounter(state, increment);
			if (state[ShiftOnWrite] != 0 && state[UseCharacterRam] == 0) ShiftDisplay(state, !increment);
			SetBusy(state, ExecutionTimeRam);
		}

		// The type of the instruction is given by its highest bit that is set
		public static void ExecuteInstruction(uint[] state, uint instruction)
		{
			if (IsBusy(state)) return;

			int executionTime = ExecutionTime;

			if (HasBit(7)) SetAddress(state, instruction & 0x7F, false);
			else if (HasBit(6)) SetAddress(state, instruction & 0x3F, true);
			else if (HasBit(5)) // Function set
			{
				state[EightBitInterface] = GetBit(4);
				state[TwoLines] = GetBit(3);
				state[LargeFont] = GetBit(2);
				state[DisplayShift] %= VisibleLineLength(state);
			}
			else if (HasBit(4)) // Cursor or display shift
			{
				bool right = HasBit(2);
				if (HasBit(3)) ShiftDisplay(state, right);
				else MoveAddressCounter(state, right);
			}
			else if (HasBit(3)) // Display on/off control
			{
				state[DisplayOn] = GetBit(2);
				state[CursorOn] = GetBit(1);
				state[BlinkOn] = GetBit(0);
			}
			else if (HasBit(2)) // Entry mode set
			{
				state[Increment] = GetBit(1);
				state[ShiftOnWrite] = GetBit(0);
			}
			else if (HasBit(1)) // Return home
			{
				ReturnHome(state);
				executionTime = ExecutionTimeClearOrHome;
			}
			else if (HasBit(0)) // Clear display
			{
				Array.Fill(state, BlankCharacter, DisplayRam, DisplayRamSize);
				ReturnHome(state);
				state[Increment] = 1;
				executionTime = ExecutionTimeClearOrHome;
			}
			else return;

			SetBusy(state, executionTime);

			uint GetBit(int index) => (instruction >> index) & 1;
			bool HasBit(int index) => GetBit(index) != 0;
		}

		static void ReturnHome(uint[] state)
		{
			SetAddress(state, 0, false);
			state[DisplayShift] = 0;
		}

		static void SetAddress(uint[] state, uint address, bool isCharacterRam)
		{
			state[AddressCounter] = address;
			state[UseCharacterRam] = isCharacterRam ? 1u : 0;
		}

		static int GetRamIndex(uint[] state)
		{
			uint address = state[AddressCounter];
			return state[UseCharacterRam] != 0 ? CharacterRam + (int)(address % CharacterRamSize) : GetDisplayRamIndex(state, address);
		}

		// In two-line mode the first line has addresses 0x00 to 0x27, and the second line 0x40 to 0x67. With a single line it's 0x00 to 0x4F.
		static int GetDisplayRamIndex(uint[] state, uint address)
		{
			if (state[TwoLines] != 0 && address >= SecondLineAddress) address = address - SecondLineAddress + LineLength;
			return DisplayRam + (int)(address % DisplayRamSize);
		}

		static void MoveAddressCounter(uint[] state, bool forwards)
		{
			uint address = state[AddressCounter];

			if (state[UseCharacterRam] != 0)
			{
				address = (forwards ? address + 1 : address + CharacterRamSize - 1) % CharacterRamSize;
			}
			else if (state[TwoLines] != 0)
			{
				const uint lastAddressA = LineLength - 1;
				const uint lastAddressB = SecondLineAddress + LineLength - 1;

				if (forwards) address = address == lastAddressA ? SecondLineAddress : address >= lastAddressB ? 0 : address + 1;
				else address = address == 0 ? lastAddressB : address == SecondLineAddress ? lastAddressA : address - 1;
			}
			else
			{
				const uint lastAddress = DisplayRamSize - 1;
				if (forwards) address = address >= lastAddress ? 0 : address + 1;
				else address = address == 0 ? lastAddress : address - 1;
			}

			state[AddressCounter] = address;
		}

		static uint VisibleLineLength(uint[] state) => state[TwoLines] != 0 ? LineLength : DisplayRamSize;

		// Shift is the position in the line of the leftmost visible character, so it decreases when the display is shifted to the right
		static void ShiftDisplay(uint[] state, bool right)
		{
			uint length = VisibleLineLength(state);
			state[DisplayShift] = (state[DisplayShift] + (right ? length - 1 : 1)) % length;
		}

		// ---- Display ----

		// Get the dots of the character at the given position (leftmost dot of each row is the most significant bit).
		// The blinking cursor alternates between displaying the character and a filled block, depending on the given phase.
		public static void GetCharacterDots(uint[] state, int line, int column, bool blinkPhase, Span<uint> rows)
		{
			rows.Clear();
			if (state[DisplayOn] == 0) return;

			bool twoLines = state[TwoLines] != 0;
			bool largeFont = !twoLines && state[LargeFont] != 0;
			if (line > 0 && !twoLines && !largeFont) return;

			uint address = (state[DisplayShift] + (uint)column) % VisibleLineLength(state);
			if (twoLines && line > 0) address += SecondLineAddress;

			uint characterCode = state[GetDisplayRamIndex(state, address)];
			bool hasCursor = state[UseCharacterRam] == 0 && state[AddressCounter] == address;

			// The 5x11 font has only a single line, whose lowest rows are displayed at the top of the module's second line
			int firstRow = largeFont ? line * RowsPerCharacter : 0;
			int numRows = largeFont ? 11 : RowsPerCharacter;
			int cursorRow = numRows - 1;

			for (int i = 0; i < rows.Length; i++)
			{
				int row = firstRow + i;
				if (row >= numRows) break;

				rows[i] = GetCharacterRow(state, characterCode, row, largeFont);

				if (hasCursor)
				{
					bool isBlock = state[BlinkOn] != 0 && blinkPhase;
					bool isUnderline = state[CursorOn] != 0 && row == cursorRow;
					if (isBlock || isUnderline) rows[i] = (1 << DotsPerRow) - 1;
				}
			}
		}

		static uint GetCharacterRow(uint[] state, uint characterCode, int row, bool largeFont)
		{
			if (characterCode >= 0x10) return LcdCharacterRom.GetRow(characterCode, row);

			// First 16 codes are the characters defined by the user: 8 of them with 5x8 dots, or 4 with 5x11 dots
			uint offset = largeFont ? ((characterCode >> 1) & 0b11) * 16 : (characterCode & 0b111) * 8;
			return state[CharacterRam + (int)offset + row] & ((1 << DotsPerRow) - 1);
		}
	}
}
