using DigitalLogicSimEvoMod.Engine;
using Newtonsoft.Json;

namespace DigitalLogicSimEvoMod.Description.Types.SubTypes
{
	public struct SubChipDescription
	{
		public string Name;
		public int ID; // Unique within parent chip. ID > 0
		public string Label;
		public Vector2 Position;
		public OutputPinColourInfo[] OutputPinColourInfo;

		// Arbitrary data for specific chip types:
		// ROM: stores memory contents
		// BUS: stores id of linked bus pair (origin/terminus), and horizontal flip value (0 = no, 1 = yes)
		// KEY: stores bound key code
		// RESISTOR: stores resistance in ohms
		// Otherwise is null
		public uint[] InternalData;

		// Overrides the default colour of the chip. Null (and left out of the save file) if not changed by the player.
		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)] public Color? Colour;

		// Are the labels of the inputs and outputs displayed (left out of the save file if not)
		[JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool ShowPinLabels;

		public SubChipDescription(string name, int id, string label, Vector2 position, OutputPinColourInfo[] outputPinColInfo, uint[] internalData = null, Color? colour = null, bool showPinLabels = false)
		{
			Name = name;
			ID = id;
			Label = label;
			Position = position;
			OutputPinColourInfo = outputPinColInfo;
			InternalData = internalData;
			Colour = colour;
			ShowPinLabels = showPinLabels;
		}
	}

	public struct OutputPinColourInfo
	{
		public PinColour PinColour;
		public int PinID;

		public OutputPinColourInfo(PinColour pinColour, int pinID)
		{
			PinColour = pinColour;
			PinID = pinID;
		}
	}
}