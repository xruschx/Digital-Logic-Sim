using DLS.Description.Types;
using DLS.Description.Types.SubTypes;

namespace DLS.DigitalLogicSimEvoMod.Elements
{
	// Light-emitting diode. This is not colorable, since the colour is given by the manufacturer, and determines the voltage and current of the LED.
	public sealed class LedInstance(ChipDescription description, SubChipDescription subChipDesc) : SubChipInstance(description, subChipDesc)
	{
		public float Brightness; // between 0 and 1 (updated from simulation)
	}
}
