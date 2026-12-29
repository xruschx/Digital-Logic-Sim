namespace DLS.DigitalLogicSimEvoMod.Interaction.Interfaces
{
	// Element which can be rotated in steps of 90 degrees
	public interface IRotatable : IMoveable
	{
		// Subchips of all types share the same class, but only some of the types can be rotated
		bool CanRotate { get; }

		// Number of clockwise quarter turns
		int Rotation { get; }

		void SetRotation(int quarterTurns);
	}
}
