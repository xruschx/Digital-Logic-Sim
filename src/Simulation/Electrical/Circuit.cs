using System;
using System.Collections.Generic;
using System.Linq;
using DigitalLogicSimEvoMod.Description;
using DigitalLogicSimEvoMod.Description.Helpers;
using DigitalLogicSimEvoMod.Description.Types.SubTypes;
using DigitalLogicSimEvoMod.Simulation.BuiltinChips;

namespace DigitalLogicSimEvoMod.Simulation.Electrical
{
	// Simulation of the electrical components (transistors and resistors) inside of a chip, including those in its subchips.
	//
	// Unlike with digital chips, current can flow through these in either direction, and the voltage of a net depends on everything
	// that's connected to it. So, instead of being processed one after another, they're simulated as follows:
	// 1) On modification: find all nets that connect to an electrical component (across the boundaries of custom chips).
	//    These are grouped into blocks, which are separated from one another by the base resistors of the transistors.
	// 2) At the start of each simulation step, digital outputs are converted to voltages. The voltages inside of each block are then
	//    calculated, based on the voltages that the surrounding blocks had in the previous step. This means that a signal takes one step to
	//    pass through a transistor gate, which allows for things such as latches and oscillators.
	// 3) Voltages are converted back to logic levels, which are then seen by the digital chips.
	public sealed class Circuit
	{
		SimChip root;
		readonly List<SimPin> pins = [];
		readonly List<SimPin> allSolvedPins = [];
		readonly HashSet<SimPin> pinsNotAlwaysDriven = [];
		bool isFirstStep;

		readonly List<Net> nets = [];
		readonly List<Resistor> resistors = [];
		readonly List<Transistor> transistors = [];
		readonly List<Led> leds = [];
		readonly List<DamageableElement> damageableElements = []; // all of the transistors and leds
		readonly List<CircuitBlock> blocks = [];
		readonly List<CircuitBlock> blocksToUpdate = [];

		// Must be called whenever the chip (or any chip inside of it) has been modified
		public void Rebuild(SimChip rootChip)
		{
			root = rootChip;
			isFirstStep = true;
			pinsNotAlwaysDriven.Clear();
			Build();

			// Give damaged components another chance, as the player may have fixed the circuit
			foreach (DamageableElement element in damageableElements) element.Repair();
			foreach (Transistor transistor in transistors) transistor.ResetBaseResistorWarning();
		}

		public void Step()
		{
			if (nets.Count == 0) return;

			UpdateDrivers();
			UpdateResistances();

			blocksToUpdate.Clear();
			foreach (CircuitBlock block in blocks)
			{
				if (!block.NeedsUpdate()) continue;

				// Occasionally delay some of the blocks at random, to decide the outcome of race conditions
				// (such as an SR latch having both inputs enabled, and then released)
				if (Simulator.canDynamicReorderThisFrame && Simulator.RandomBool()) continue;

				block.Solve();
				blocksToUpdate.Add(block);
			}

			foreach (CircuitBlock block in blocksToUpdate) block.ApplySolution();

			foreach (Transistor transistor in transistors) transistor.UpdateBaseResistorWarning();
			foreach (DamageableElement element in damageableElements) element.UpdateDamage();

			if (blocksToUpdate.Count > 0)
			{
				foreach (Resistor resistor in resistors) resistor.StoreReadings();
			}

			foreach (Net net in nets) net.ApplyStateToPins();
		}

		void UpdateDrivers()
		{
			bool needsRebuild = false;

			foreach (Net net in nets)
			{
				if (net.Drivers.Count == 0 || net.UpdateDrivers()) continue;

				// The outputs of a new chip are disconnected until it has been processed for the first time, so this doesn't mean anything yet
				if (isFirstStep) continue;

				// Found out that the digital outputs of this net can all be inactive at the same time (for example a tri-state buffer).
				pinsNotAlwaysDriven.UnionWith(net.Drivers);
				needsRebuild = true;
			}

			isFirstStep = false;

			if (needsRebuild)
			{
				Build();
				foreach (Net net in nets) net.UpdateDrivers();
			}
		}

		void UpdateResistances()
		{
			bool anyChanged = false;

			foreach (Resistor resistor in resistors)
			{
				if (!resistor.UpdateResistance()) continue;
				anyChanged = true;
				resistor.NetA.Block?.RequestUpdate();
				resistor.NetB.Block?.RequestUpdate();
			}

			if (!anyChanged) return;

			foreach (Transistor transistor in transistors) transistor.ResetBaseResistorWarning();
			foreach (DamageableElement element in damageableElements) element.Repair();
		}

		// ---- Setup ----

		void Build()
		{
			foreach (SimPin pin in allSolvedPins) pin.IsSolved = false;
			allSolvedPins.Clear();
			pins.Clear();
			nets.Clear();
			resistors.Clear();
			transistors.Clear();
			leds.Clear();
			damageableElements.Clear();
			blocks.Clear();

			List<SimChip> electricalChips = [];
			FindElectricalChips(root, electricalChips);
			if (electricalChips.Count == 0) return;

			Dictionary<SimPin, Net> netFromPin = CreateNets(electricalChips);
			CreateElements(electricalChips, netFromPin);
			CreateBlocks();
		}

		static void FindElectricalChips(SimChip chip, List<SimChip> found)
		{
			foreach (SimChip subChip in chip.SubChips)
			{
				if (subChip.IsElectrical) found.Add(subChip);
				else FindElectricalChips(subChip, found);
			}
		}

		Dictionary<SimPin, Net> CreateNets(List<SimChip> electricalChips)
		{
			// Join all pins that are connected to each other
			CollectPins(root);
			DisjointSets sets = new(pins.Count);

			foreach (SimPin pin in pins)
			{
				foreach (SimPin target in pin.ConnectedTargetPins)
				{
					if (IsCollected(target)) sets.Join(pin.CircuitIndex, target.CircuitIndex);
				}
			}

			JoinBuses(root, sets);

			// Create nets for the pins of electrical components
			Dictionary<int, Net> netFromSet = [];
			foreach (SimChip chip in electricalChips)
			{
				foreach (SimPin pin in chip.InputPins.Concat(chip.OutputPins))
				{
					int set = sets.Find(pin.CircuitIndex);
					if (netFromSet.ContainsKey(set)) continue;
					Net net = new();
					netFromSet.Add(set, net);
					nets.Add(net);
				}
			}

			// Add all of the other pins
			Dictionary<SimPin, Net> netFromPin = [];
			foreach (SimPin pin in pins)
			{
				if (!netFromSet.TryGetValue(sets.Find(pin.CircuitIndex), out Net net)) continue;
				netFromPin.Add(pin, net);
				pin.IsElectricalDriver = IsDriver(pin);
				if (pin.IsElectricalDriver) net.Drivers.Add(pin);
			}

			foreach (Net net in nets) net.IsRail = net.Drivers.Count > 0 && !net.Drivers.Any(pinsNotAlwaysDriven.Contains);

			// Pins on a rail can simply receive the state of the digital output as usual (without delay). In all other cases it is determined by the circuit.
			foreach ((SimPin pin, Net net) in netFromPin)
			{
				if (!net.IsRail || pin.parentChip.IsElectrical) MarkAsSolved(pin, net);
			}

			foreach ((SimPin pin, Net net) in netFromPin)
			{
				if (!pin.parentChip.IsElectrical) continue;
				foreach (SimPin target in pin.ConnectedTargetPins)
				{
					if (IsCollected(target)) MarkAsSolved(target, net);
				}
			}

			return netFromPin;
		}

		void MarkAsSolved(SimPin pin, Net net)
		{
			if (pin.IsSolved) return;
			pin.IsSolved = true;
			net.SolvedPins.Add(pin);
			allSolvedPins.Add(pin);
		}

		void CollectPins(SimChip chip)
		{
			foreach (SimPin pin in chip.InputPins) AddPin(pin);
			foreach (SimPin pin in chip.OutputPins) AddPin(pin);
			foreach (SimChip subChip in chip.SubChips) CollectPins(subChip);

			void AddPin(SimPin pin)
			{
				pin.CircuitIndex = pins.Count;
				pins.Add(pin);
			}
		}

		// (pins can still have a connection to a chip that has just been removed)
		bool IsCollected(SimPin pin) => pin.CircuitIndex < pins.Count && pins[pin.CircuitIndex] == pin;

		// Buses are nothing but a wire
		static void JoinBuses(SimChip chip, DisjointSets sets)
		{
			foreach (SimChip subChip in chip.SubChips)
			{
				if (subChip.ChipType == ChipType.Bus_1Bit) sets.Join(subChip.InputPins[0].CircuitIndex, subChip.OutputPins[0].CircuitIndex);
				else JoinBuses(subChip, sets);
			}
		}

		bool IsDriver(SimPin pin)
		{
			SimChip chip = pin.parentChip;
			if (pin.isInput) return chip == root;
			return chip.IsBuiltin && !chip.IsElectrical && chip.ChipType != ChipType.Bus_1Bit;
		}

		void CreateElements(List<SimChip> electricalChips, Dictionary<SimPin, Net> netFromPin)
		{
			HashSet<Net> netsWithKnownVoltage = [];

			foreach (SimChip chip in electricalChips)
			{
				if (chip.ChipType == ChipType.Resistor)
				{
					Net a = netFromPin[chip.InputPins[0]];
					Net b = netFromPin[chip.OutputPins[0]];
					resistors.Add(new Resistor(chip, a, b));
					RestoreVoltages(chip, ResistorChip.VoltagesIndex, a, b);
				}
				else if (ChipTypeHelper.IsElectricalLedType(chip.ChipType))
				{
					Net anode = netFromPin[chip.InputPins[0]];
					Net cathode = netFromPin[chip.OutputPins[0]];
					leds.Add(new Led(chip, anode, cathode));
					RestoreVoltages(chip, LedChip.VoltagesIndex, anode, cathode);
				}
				else
				{
					Net b = netFromPin[chip.InputPins[0]];
					Net c = netFromPin[chip.OutputPins[0]];
					Net e = netFromPin[chip.OutputPins[1]];
					b.ConnectsToBase = true;
					chip.IsMissingBaseResistor = IsMissingBaseResistor(b);
					transistors.Add(new Transistor(chip, b, c, e));
					RestoreVoltages(chip, BC547Chip.VoltagesIndex, b, c, e);
				}
			}

			damageableElements.AddRange(transistors);
			damageableElements.AddRange(leds);

			// Continue from the voltages that were last stored in the components (these are all zero if the component is new)
			void RestoreVoltages(SimChip chip, int startIndex, params ReadOnlySpan<Net> terminals)
			{
				for (int i = 0; i < terminals.Length; i++)
				{
					float voltage = ElectricalState.Read(chip.InternalState, startIndex + i);
					if (voltage != 0 && netsWithKnownVoltage.Add(terminals[i])) terminals[i].Voltage = voltage;
				}
			}
		}

		// If the base is connected directly to a digital output, then nothing limits the current flowing through it. Besides potentially damaging the
		// transistor, this also lets the signal pass from the base to the emitter and collector. (A base that's always connected to ground is fine though)
		static bool IsMissingBaseResistor(Net baseNet) => baseNet.Drivers.Any(pin => pin.parentChip.ChipType != ChipType.GND);

		void CreateBlocks()
		{
			Dictionary<Net, int> indices = nets.Index().ToDictionary(n => n.Item, n => n.Index);
			DisjointSets sets = new(nets.Count);

			foreach (Transistor t in transistors)
			{
				Join(t.Base, t.Collector);
				Join(t.Collector, t.Emitter);
				Join(t.Base, t.Emitter);
			}

			foreach (Led led in leds) Join(led.Anode, led.Cathode);

			foreach (Resistor r in resistors)
			{
				if (!r.NetA.ConnectsToBase && !r.NetB.ConnectsToBase) Join(r.NetA, r.NetB);
			}

			Dictionary<int, BlockContents> contents = [];
			foreach (Net net in nets)
			{
				if (!net.IsRail) GetContents(net).Nets.Add(net);
			}

			foreach (Resistor r in resistors)
			{
				if (!r.NetA.IsRail) GetContents(r.NetA).Resistors.Add(r);
				if (!r.NetB.IsRail && (r.NetA.IsRail || GetSet(r.NetA) != GetSet(r.NetB))) GetContents(r.NetB).Resistors.Add(r);
			}

			// If all terminals are connected to rails, then the transistor (or led) gets a block of its own
			int nextOwnBlock = -1;
			foreach (Transistor t in transistors)
			{
				Net net = !t.Base.IsRail ? t.Base : !t.Collector.IsRail ? t.Collector : !t.Emitter.IsRail ? t.Emitter : null;
				(net != null ? GetContents(net) : CreateOwnContents()).Transistors.Add(t);
			}

			foreach (Led led in leds)
			{
				Net net = !led.Anode.IsRail ? led.Anode : !led.Cathode.IsRail ? led.Cathode : null;
				(net != null ? GetContents(net) : CreateOwnContents()).Leds.Add(led);
			}

			foreach (BlockContents c in contents.Values)
			{
				CircuitBlock block = new(c.Nets, c.Resistors, c.Transistors, c.Leds);
				foreach (Net net in c.Nets) net.Block = block;
				foreach (Led led in c.Leds) led.Block = block;
				foreach (Transistor t in c.Transistors)
				{
					t.Block = block;
					t.HasLedInBlock = c.Leds.Count > 0;
				}

				blocks.Add(block);
			}

			// (rails have a fixed voltage, so they don't link the components connected to them)
			void Join(Net a, Net b)
			{
				if (!a.IsRail && !b.IsRail) sets.Join(indices[a], indices[b]);
			}

			int GetSet(Net net) => sets.Find(indices[net]);

			BlockContents GetContents(Net net)
			{
				int set = GetSet(net);
				if (!contents.TryGetValue(set, out BlockContents value))
				{
					value = new BlockContents();
					contents.Add(set, value);
				}

				return value;
			}

			BlockContents CreateOwnContents()
			{
				BlockContents value = new();
				contents.Add(nextOwnBlock--, value);
				return value;
			}
		}

		sealed class BlockContents
		{
			public readonly List<Net> Nets = [];
			public readonly List<Resistor> Resistors = [];
			public readonly List<Transistor> Transistors = [];
			public readonly List<Led> Leds = [];
		}

		sealed class DisjointSets(int count)
		{
			readonly int[] parents = Enumerable.Range(0, count).ToArray();

			public int Find(int i)
			{
				while (parents[i] != i)
				{
					parents[i] = parents[parents[i]];
					i = parents[i];
				}

				return i;
			}

			public void Join(int a, int b) => parents[Find(a)] = Find(b);
		}
	}
}
