using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Seb.Types;

namespace DigitalLogicSimEvoMod.Interaction.Interfaces
{
	public interface IMoveable : IInteractable
	{
		Vector2 Position { get; set; }
		Vector2 MoveStartPosition { get; set; }
		Vector2 StraightLineReferencePoint { get; set; }
		bool HasReferencePointForStraightLineMovement { get; set; }
		bool IsSelected { get; set; }
		bool IsValidMovePos { get; set; }
		Vector2 SnapPoint { get; }
		Bounds2D SelectionBoundingBox { get; }
		Bounds2D BoundingBox { get; }
		int ID { get; }

		bool ShouldBeIncludedInSelectionBox(Vector2 selectionCentre, Vector2 selectionSize);
	}
}