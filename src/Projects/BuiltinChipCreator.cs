using System;
using System.Collections.Generic;
using System.Linq;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Elements;
using DigitalLogicSimEvoMod.Helpers;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Simulation.BuiltinChips;
using static DigitalLogicSimEvoMod.Graphics.DrawSettings;

namespace DigitalLogicSimEvoMod.Projects
{
	// Helper functions for creating the descriptions of built-in chips (the descriptions themselves are defined in the class of each chip)
	public static class BuiltinChipCreator
	{
		static readonly Color ChipCol_SplitMerge = new(0.1f, 0.1f, 0.1f); //new(0.8f, 0.8f, 0.8f);
		static readonly Color ChipCol_IntegratedCircuit = new(0.16f, 0.2f, 0.26f);

		public static ChipDescription[] CreateAllBuiltinChipDescriptions() => BuiltinChipRegistry.All.Select(chip => chip.CreateDescription()).ToArray();

		public static ChipDescription CreateBitConversionChip(IBuiltinChip chip, PinBitCount bitCountIn, PinBitCount bitCountOut, int numIn, int numOut)
		{
			PinDescription[] inputPins = new PinDescription[numIn];
			PinDescription[] outputPins = new PinDescription[numOut];

			for (int i = 0; i < numIn; i++)
			{
				string pinName = GetPinName(i, numIn, true);
				inputPins[i] = CreatePinDescription(pinName, i, bitCountIn);
			}

			for (int i = 0; i < numOut; i++)
			{
				string pinName = GetPinName(i, numOut, false);
				outputPins[i] = CreatePinDescription(pinName, numIn + i, bitCountOut);
			}

			float height = SubChipInstance.MinChipHeightForPins(inputPins, outputPins);
			Vector2 size = new(GridSize * 9, height);

			return CreateBuiltinChipDescription(chip, size, ChipCol_SplitMerge, inputPins, outputPins);
		}

		static string GetPinName(int pinIndex, int pinCount, bool isInput)
		{
			string letter = " " + (char)('A' + pinCount - pinIndex - 1);
			if (pinCount == 1) letter = "";
			return (isInput ? "IN" : "OUT") + letter;
		}

		public static ChipDescription CreateBuiltinChipDescription(IBuiltinChip chip, Vector2 size, Color col, PinDescription[] inputs, PinDescription[] outputs, DisplayDescription[] displays = null, NameDisplayLocation nameLoc = NameDisplayLocation.Centre)
		{
			string name = chip.Name;
			ValidatePinIDs(inputs, outputs, name);

			return new ChipDescription
			{
				Name = name,
				NameLocation = nameLoc,
				Colour = col,
				Size = new Vector2(size.x, size.y),
				InputPins = inputs ?? [],
				OutputPins = outputs ?? [],
				SubChips = [],
				Wires = [],
				Displays = displays,
				ChipType = chip.ChipType
			};
		}

		// Create description with the size and colour shared by all of the integrated circuits
		public static ChipDescription CreateIntegratedCircuitDescription(IBuiltinChip chip, PinDescription[] inputs, PinDescription[] outputs)
		{
			Vector2 size = new(CalculateGridSnappedWidth(GridSize * 12), SubChipInstance.MinChipHeightForPins(inputs, outputs));
			return CreateBuiltinChipDescription(chip, size, ChipCol_IntegratedCircuit, inputs, outputs);
		}

		public static PinDescription CreatePinDescription(string name, int id, PinBitCount bitCount = PinBitCount.Bit1) =>
			new(
				name,
				id,
				Vector2.zero,
				bitCount,
				PinColour.Red,
				PinValueDisplayMode.Off
			);

		public static float CalculateGridSnappedWidth(float desiredWidth) =>
			// Calculate width such that spacing between an input and output pin on chip will align with grid
			GridHelper.SnapToGridForceEven(desiredWidth) - (ChipOutlineWidth - 2 * SubChipPinInset);

		static void ValidatePinIDs(PinDescription[] inputs, PinDescription[] outputs, string chipName)
		{
			HashSet<int> pinIDs = [];

			AddPins(inputs);
			AddPins(outputs);
			return;

			void AddPins(PinDescription[] pins)
			{
				if (pins == null) return;
				foreach (PinDescription pin in pins)
				{
					if (!pinIDs.Add(pin.ID))
					{
						throw new InvalidOperationException($"Pin has duplicate ID ({pin.ID}) in builtin chip: {chipName}");
					}
				}
			}
		}
	}
}