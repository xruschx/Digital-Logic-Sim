using DigitalLogicSimEvoMod.Engine;

namespace DigitalLogicSimEvoMod.Interaction.Interfaces
{
	// Element whose colour can be changed by the player from its context menu
	public interface IColorable : IMoveable
	{
		// The colour which is currently displayed
		Color Colour { get; }

		// Colour chosen by the player for this specific element (null if using the default colour)
		Color? CustomColour { get; set; }
	}
}
