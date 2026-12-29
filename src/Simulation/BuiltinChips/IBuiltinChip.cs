using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Simulation.BuiltinChips
{
	// Built-in chip: its description (name, pins, size, colour, etc.) and simulation behaviour.
	// To add a new chip, implement this interface and register the class in BuiltinChipRegistry.
	// Note: a single instance is shared by all chips of the same type, so anything that has to be remembered between simulation
	// steps must be stored in the internal state of the given SimChip (never in fields of the implementing class).
	public interface IBuiltinChip
	{
		ChipType ChipType { get; }
		string Name { get; }

		// Short explanation of what the chip is, displayed next to its name in the library (optional)
		string Summary => null;

		// Create description of the pins and appearance (see helper functions in BuiltinChipCreator)
		ChipDescription CreateDescription();

		// Calculate output pin states (and update internal state) based on the current input pin states
		void Process(SimChip chip);

		// Create the initial internal state of a new sim chip. Saved state (rom data, etc.) may be null.
		// By default this is a copy of the saved state. Chips which need some memory of their own should provide it here instead.
		uint[] CreateInternalState(uint[] savedState) => savedState is { Length: > 0 } ? [.. savedState] : [];

		// The number of values at the start of the internal state which are set by the player (such as rom data, or a key binding).
		// These are part of the chip's description, as opposed to the values following them, which are controlled by the simulation.
		int NumPlayerSetValues => 0;
	}
}
