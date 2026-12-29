using System;

namespace DigitalLogicSimEvoMod.SaveSystem
{
	// Overview of a saved state of work, for choosing which one to load
	public class WorkStateInfo
	{
		public string Path;
		public string ProjectName;
		public string ChipName; // empty if the chip has never been saved
		public DateTime SaveTime;
		public string Problem; // reason for why the state can't be loaded (null if there is no problem)
	}
}
