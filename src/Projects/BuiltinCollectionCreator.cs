using System.Collections.Generic;
using System.Linq;
using DigitalLogicSimEvoMod.Description.Helpers;
using DigitalLogicSimEvoMod.Description.Types;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;

namespace DigitalLogicSimEvoMod.Projects
{
	public static class BuiltinCollectionCreator
	{
		public const string BasicCollectionName = "BASIC";

		public const string IntegratedCircuitsCollectionName = "74LS";

		public const string ElectricalComponentsCollectionName = "ELECTRICAL";

		public const string DisplayCollectionName = "DISPLAY";

		static readonly ChipType[] electricalComponents =
		[
			ChipType.BC547,
			ChipType.Resistor,
			ChipType.VCC,
			ChipType.GND,
			ChipType.LED_Red,
			ChipType.LED_Green,
			ChipType.LED_Blue,
			ChipType.LED_Yellow
		];

		static readonly ChipType[] logicGates =
		[
			ChipType.Nand,
			ChipType.And,
			ChipType.Or,
			ChipType.Not,
			ChipType.Nor,
			ChipType.Xor,
			ChipType.Xnor
		];

		static readonly ChipType[] displayModules =
		[
			ChipType.LCD_16x2
		];

		static readonly ChipType[] integratedCircuits =
		[
			ChipType.IC_74LS00,
			ChipType.IC_74LS04,
			ChipType.IC_74LS08,
			ChipType.IC_74LS32,
			ChipType.IC_74LS86,
			ChipType.IC_74LS107,
			ChipType.IC_74LS138,
			ChipType.IC_74LS139,
			ChipType.IC_74LS157,
			ChipType.IC_74LS161,
			ChipType.IC_74LS173,
			ChipType.IC_74LS181,
			ChipType.IC_74189,
			ChipType.IC_74LS245,
			ChipType.IC_74LS273
		];

		public static StarredItem[] GetDefaultStarredList()
		{
			return
			[
				new("IN/OUT", true),
				new(ChipTypeHelper.GetName(ChipType.Nand), false)
			];
		}

		public static ChipCollection[] CreateDefaultChipCollections()
		{
			return
			[
				CreateChipCollection(BasicCollectionName, [.. logicGates, ChipType.Clock, ChipType.Pulse, ChipType.Key, ChipType.TriStateBuffer]),
				CreateChipCollection("IN/OUT",
					ChipType.In_1Bit,
					ChipType.In_4Bit,
					ChipType.In_8Bit,
					ChipType.Out_1Bit,
					ChipType.Out_4Bit,
					ChipType.Out_8Bit
				),
				CreateChipCollection("MERGE/SPLIT",
					ChipType.Merge_1To4Bit,
					ChipType.Merge_1To8Bit,
					ChipType.Merge_4To8Bit,
					ChipType.Split_4To1Bit,
					ChipType.Split_8To4Bit,
					ChipType.Split_8To1Bit
				),
				CreateChipCollection("BUS",
					ChipType.Bus_1Bit,
					ChipType.Bus_4Bit,
					ChipType.Bus_8Bit
				),
				CreateChipCollection(DisplayCollectionName,
					ChipType.SevenSegmentDisplay,
					ChipType.DisplayDot,
					ChipType.DisplayRGB,
					ChipType.DisplayLED,
					ChipType.LCD_16x2
				),
				CreateChipCollection("MEMORY",
					ChipType.Rom_256x16
				),
				CreateChipCollection(IntegratedCircuitsCollectionName, integratedCircuits),
				CreateChipCollection(ElectricalComponentsCollectionName, electricalComponents)
			];
		}

		// Projects created before a chip was added to Digital Logic Sim Evo Mod don't have it in any of their collections, so add it here.
		// (If the player has moved it to some other collection, then it is left there)
		public static void AddMissingChips(List<ChipCollection> collections, ChipLibrary library)
		{
			AddMissingLogicGates(collections, library);
			AddMissingChips(collections, library, IntegratedCircuitsCollectionName, integratedCircuits);
			AddMissingChips(collections, library, ElectricalComponentsCollectionName, electricalComponents);
			AddMissingChips(collections, library, DisplayCollectionName, displayModules);
		}

		// Gates are inserted after the NAND gate, in whichever collection it is (since the player may have renamed the collection)
		static void AddMissingLogicGates(List<ChipCollection> collections, ChipLibrary library)
		{
			string nandName = ChipTypeHelper.GetName(ChipType.Nand);
			ChipCollection collection = collections.FirstOrDefault(c => c.Chips.Any(chip => ChipDescription.NameMatch(chip, nandName)));

			if (collection == null)
			{
				AddMissingChips(collections, library, BasicCollectionName, logicGates);
				return;
			}

			int insertIndex = collection.Chips.FindIndex(chip => ChipDescription.NameMatch(chip, nandName)) + 1;

			foreach (ChipType type in logicGates)
			{
				string chipName = ChipTypeHelper.GetName(type);
				if (IsMissing(collections, library, chipName)) collection.Chips.Insert(insertIndex++, chipName);
			}
		}

		// (not counted as missing if replaced by a custom chip with the same name)
		static bool IsMissing(List<ChipCollection> collections, ChipLibrary library, string chipName) =>
			library.IsBuiltinChip(chipName) && !collections.Any(c => c.Chips.Any(chip => ChipDescription.NameMatch(chip, chipName)));

		static void AddMissingChips(List<ChipCollection> collections, ChipLibrary library, string collectionName, ChipType[] chipTypes)
		{
			foreach (ChipType type in chipTypes)
			{
				string chipName = ChipTypeHelper.GetName(type);
				if (!IsMissing(collections, library, chipName)) continue;

				ChipCollection collection = collections.FirstOrDefault(c => ChipDescription.NameMatch(c.Name, collectionName));
				if (collection == null)
				{
					collection = new ChipCollection(collectionName);
					collections.Add(collection);
				}

				collection.Chips.Add(chipName);
			}
		}

		static ChipCollection CreateChipCollection(string name, params ChipType[] chipTypes)
		{
			return new ChipCollection(name, chipTypes.Select(ChipTypeHelper.GetName).ToArray());
		}
	}
}