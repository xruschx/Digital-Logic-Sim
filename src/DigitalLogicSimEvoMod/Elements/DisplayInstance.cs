using System.Collections.Generic;
using DLS.Description;
using Seb.Types;

namespace DLS.DigitalLogicSimEvoMod
{
	public class DisplayInstance
	{
		public List<DisplayInstance> ChildDisplays;
		public DisplayDescription Desc;
		public ChipType DisplayType;
		public Bounds2D LastDrawBounds;
	}
}