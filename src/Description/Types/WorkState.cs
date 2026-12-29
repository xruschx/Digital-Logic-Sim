using System;
using System.Collections.Generic;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Simulation;
using Newtonsoft.Json;

namespace DigitalLogicSimEvoMod.Description.Types
{
	// Everything needed for continuing to work on a project where the player left off: the chip being edited (including changes which
	// haven't been saved to the chip itself), what's being viewed, and the state of the simulation.
	public class WorkState
	{
		// ---- Info ----
		// Stored at the start of the file, so that all saved states can be listed without having to read them completely
		[JsonProperty(Order = -2)] public DateTime SaveTime;
		[JsonProperty(Order = -1)] public string ChipName => Chip?.Name;

		// The chip being edited. Name is empty if the chip has never been saved.
		public ChipDescription Chip;

		// ---- View ----
		// IDs of the subchips that have been entered in view mode (outermost first)
		public int[] ViewedSubChipIDs;
		public ChipView[] Views;
		public int GridDisplayMode;
		public bool PinNamesToggledOn;

		// ---- Simulation ----
		public bool SimPaused;
		public int SimulationFrame;
		public Dictionary<int, uint> InputPinStates; // states of the player-controlled input pins (from pin ID)
		public SimChipState Simulation;

		// Position of the camera when viewing the given chip
		public struct ChipView
		{
			public string ChipName;
			public Vector2 Position;
			public float OrthoSize;
		}
	}
}
