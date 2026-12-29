using DLS.Description;
using Seb.Engine;

namespace DLS.DigitalLogicSimEvoMod
{
	// Subchip whose colour can be changed by the player (all of them, except for LEDs)
	public sealed class ColorableSubChipInstance : SubChipInstance, IColorable
	{
		public Color? CustomColour { get; set; }

		public override Color Colour => CustomColour ?? base.Colour;

		public ColorableSubChipInstance(ChipDescription description, SubChipDescription subChipDesc) : base(description, subChipDesc)
		{
			CustomColour = subChipDesc.Colour;
		}
	}
}
