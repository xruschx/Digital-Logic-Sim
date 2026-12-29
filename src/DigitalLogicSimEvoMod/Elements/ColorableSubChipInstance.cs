using DLS.Description.Types;
using DLS.Description.Types.SubTypes;
using DLS.DigitalLogicSimEvoMod.Interaction.Interfaces;
using DLS.Engine;

namespace DLS.DigitalLogicSimEvoMod.Elements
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
