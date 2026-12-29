
namespace DigitalLogicSimEvoMod.Simulation
{
	public class SimPin
	{
		public readonly int ID;
		public readonly SimChip parentChip;
		public readonly bool isInput;
		public uint State;

		public SimPin[] ConnectedTargetPins = [];

		// Simulation frame index on which pin last received an input
		public int lastUpdatedFrameIndex;

		// Address of pin from where this pin last received its input
		public int latestSourceID;
		public int latestSourceParentChipID;

		// Number of wires that input their signal to this pin.
		// (In the case of conflicting signals, the pin chooses randomly)
		public int numInputConnections;
		public int numInputsReceivedThisFrame;

		// ---- Only used for pins that are connected to an electrical component (see Circuit) ----
		public bool IsSolved; // state is determined by the circuit, rather than by the received inputs
		public bool IsElectricalDriver; // digital output, which determines the voltage in the circuit
		public uint SolvedState;
		public int CircuitIndex;

		public SimPin(int id, bool isInput, SimChip parentChip)
		{
			this.parentChip = parentChip;
			this.isInput = isInput;
			ID = id;
			latestSourceID = -1;
			latestSourceParentChipID = -1;

			PinState.SetAllDisconnected(ref State);
		}

		// State of the wire that this pin is connected to. (Can be different from the pin's own state if that is
		// disconnected, for example if there's a pull-up resistor)
		public uint DisplayState => IsSolved ? SolvedState : State;

		public bool FirstBitHigh => PinState.FirstBitHigh(State);

		// Combine the states of consecutive 1-bit pins into a single value (first pin is the least significant bit)
		public static uint ReadBits(SimPin[] pins, int firstPinIndex, int numPins)
		{
			uint value = 0;
			for (int i = 0; i < numPins; i++)
			{
				if (pins[firstPinIndex + i].FirstBitHigh) value |= 1u << i;
			}

			return value;
		}

		// Set the states of consecutive 1-bit pins from a single value (first pin is the least significant bit)
		public static void WriteBits(SimPin[] pins, int firstPinIndex, int numPins, uint value)
		{
			for (int i = 0; i < numPins; i++)
			{
				pins[firstPinIndex + i].State = (value >> i) & 1;
			}
		}

		public static void DisconnectAll(SimPin[] pins, int firstPinIndex, int numPins)
		{
			for (int i = 0; i < numPins; i++)
			{
				PinState.SetAllDisconnected(ref pins[firstPinIndex + i].State);
			}
		}

		public void PropagateSignal()
		{
			int length = ConnectedTargetPins.Length;
			for (int i = 0; i < length; i++)
			{
				ConnectedTargetPins[i].ReceiveInput(this);
			}
		}

		// Called on sub-chip input pins, or chip dev-pins
		void ReceiveInput(SimPin source)
		{
			// If this is the first input of the frame, reset the received inputs counter to zero
			if (lastUpdatedFrameIndex != Simulator.simulationFrame)
			{
				lastUpdatedFrameIndex = Simulator.simulationFrame;
				numInputsReceivedThisFrame = 0;
			}

			bool set;

			if (IsSolved)
			{
				set = numInputsReceivedThisFrame == 0;
			}
			else if (numInputsReceivedThisFrame > 0)
			{
				// Has already received input this frame, so choose at random whether to accept conflicting input.
				// Note: for multi-bit pins, this choice is made identically for all bits, rather than individually.
				// Todo: maybe consider changing to per-bit in the future...)

				uint OR = source.State | State;
				uint AND = source.State & State;
				ushort bitsNew = (ushort)(Simulator.RandomBool() ? OR : AND); // randomly accept or reject conflicting state

				ushort mask = (ushort)(OR >> 16); // tristate flags
				bitsNew = (ushort)((bitsNew & ~mask) | ((ushort)OR & mask)); // can always accept input for tristated bits

				ushort tristateNew = (ushort)(AND >> 16);
				uint stateNew = (uint)(bitsNew | (tristateNew << 16));
				set = stateNew != State;
				State = stateNew;
			}
			else
			{
				// First input source this frame, so accept it.
				State = source.State;
				set = true;
			}

			if (set)
			{
				latestSourceID = source.ID;
				latestSourceParentChipID = source.parentChip.ID;
			}

			numInputsReceivedThisFrame++;

			// If this is a sub-chip input pin, and has received all of its connections, notify the sub-chip that the input is ready
			if (isInput && numInputsReceivedThisFrame == numInputConnections)
			{
				parentChip.numInputsReady++;
			}
		}
	}
}