namespace DigitalLogicSimEvoMod.Interaction.Interfaces
{
	// Element whose input and output labels can be shown or hidden by the player from its context menu
	public interface IPinLabelled : IMoveable
	{
		// Subchips of all types share the same class, but only some of the types have this option
		// ReSharper disable once UnusedMemberInSuper.Global
		bool CanTogglePinLabels { get; }

		// Hidden by default
		bool ShowPinLabels { get; set; }
	}
}
