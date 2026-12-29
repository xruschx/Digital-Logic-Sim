using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Interaction.Interfaces;
using DigitalLogicSimEvoMod.Engine;

namespace DigitalLogicSimEvoMod.Elements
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
