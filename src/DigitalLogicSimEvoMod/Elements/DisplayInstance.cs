using System.Collections.Generic;
using DLS.Description.Types.SubTypes;
using DLS.Seb.Types;

namespace DLS.DigitalLogicSimEvoMod.Elements
{
	public class DisplayInstance
	{
		public List<DisplayInstance> ChildDisplays;
		public DisplayDescription Desc;
		public ChipType DisplayType;
		public Bounds2D LastDrawBounds;
	}
}