using System;
using System.Collections.Generic;

namespace DigitalLogicSimEvoMod.Simulation.Electrical
{
	// Group of strongly coupled nets (for instance a single transistor gate), whose voltages are calculated together.
	// The voltages of all other nets are treated as constant while doing so.
	public sealed class CircuitBlock
	{

		const int maxIterations = 100;
		const double tolerance = 1e-6; // V
		const double minConductance = 1e-12; // to ground, so that nets without any connection have a defined voltage

		// The voltage of a net that connects to another block is slightly held back, since two otherwise floating nets
		// would just keep exchanging their voltages
		const double boundaryDamping = 0.1;

		// Net is considered to be disconnected if its resistance to everything else is above this value (ohms)
		const double floatingResistance = 5e7;

		readonly Net[] nets;
		readonly Resistor[] resistors;
		readonly Transistor[] transistors;
		readonly Led[] leds;
		readonly SparseMatrix matrix;
		readonly int[] netSlots;
		readonly int[][] resistorSlots;
		readonly int[][] transistorSlots;
		readonly int[][] ledSlots;

		// Nets outside of this block which affect it, and the voltage they had when it was last solved
		readonly Net[] externalNets;
		readonly double[] externalVoltages;

		readonly double[] rhs;
		readonly double[] solution;
		bool needsUpdate = true;

		public CircuitBlock(List<Net> nets, List<Resistor> resistors, List<Transistor> transistors, List<Led> leds)
		{
			this.nets = nets.ToArray();
			this.resistors = resistors.ToArray();
			this.transistors = transistors.ToArray();
			this.leds = leds.ToArray();

			int size = 0;
			foreach (Net net in nets) net.LocalIndex = size++;
			foreach (Transistor t in transistors) t.InternalEmitterIndex = size++;

			List<(int, int)> connections = [];
			HashSet<Net> external = [];

			foreach (Resistor r in resistors)
			{
				if (Owns(r.NetA) && Owns(r.NetB)) connections.Add((r.NetA.LocalIndex, r.NetB.LocalIndex));
				AddExternal(r.NetA);
				AddExternal(r.NetB);
			}

			foreach (Transistor t in transistors)
			{
				int[] indices = TerminalIndices(t);
				foreach (int a in indices)
				{
					foreach (int b in indices)
					{
						if (a >= 0 && b >= 0) connections.Add((a, b));
					}
				}

				AddExternal(t.Base);
				AddExternal(t.Collector);
				AddExternal(t.Emitter);
			}

			foreach (Led led in leds)
			{
				if (Owns(led.Anode) && Owns(led.Cathode)) connections.Add((led.Anode.LocalIndex, led.Cathode.LocalIndex));
				AddExternal(led.Anode);
				AddExternal(led.Cathode);
			}

			matrix = new SparseMatrix(size, connections);
			rhs = new double[size];
			solution = new double[size];
			externalNets = [.. external];
			externalVoltages = new double[externalNets.Length];

			netSlots = Array.ConvertAll(this.nets, n => matrix.GetSlot(n.LocalIndex, n.LocalIndex));
			resistorSlots = Array.ConvertAll(this.resistors, r => CreateSlots([IndexOf(r.NetA), IndexOf(r.NetB)]));
			transistorSlots = Array.ConvertAll(this.transistors, t => CreateSlots(TerminalIndices(t)));
			ledSlots = Array.ConvertAll(this.leds, led => CreateSlots([IndexOf(led.Anode), IndexOf(led.Cathode)]));

			void AddExternal(Net net)
			{
				if (!Owns(net)) external.Add(net);
			}
		}

		bool Owns(Net net) => net.LocalIndex >= 0 && net.LocalIndex < nets.Length && nets[net.LocalIndex] == net;

		int IndexOf(Net net) => Owns(net) ? net.LocalIndex : -1;

		int[] TerminalIndices(Transistor t) => [IndexOf(t.Base), IndexOf(t.Collector), IndexOf(t.Emitter), t.InternalEmitterIndex];

		int[] CreateSlots(int[] indices)
		{
			int n = indices.Length;
			int[] slots = new int[n * n];
			for (int i = 0; i < slots.Length; i++)
			{
				int row = indices[i / n];
				int col = indices[i % n];
				slots[i] = row >= 0 && col >= 0 ? matrix.GetSlot(row, col) : -1;
			}

			return slots;
		}

		public void RequestUpdate() => needsUpdate = true;

		public bool NeedsUpdate()
		{
			if (needsUpdate) return true;

			for (int i = 0; i < externalNets.Length; i++)
			{
				if (Math.Abs(externalNets[i].Voltage - externalVoltages[i]) > tolerance) return true;
			}

			return false;
		}

		// Calculate voltages of the nets in this block. These are not applied until calling ApplySolution
		public void Solve()
		{
			for (int i = 0; i < externalNets.Length; i++) externalVoltages[i] = externalNets[i].Voltage;

			// If there's no convergence, then try again with the voltages being tied to their current values more and more strongly
			// (as if the nets had some capacitance). In that case it takes more than one step for them to settle.
			double inertia = 0;
			while (!TrySolve(inertia) && inertia < 1)
			{
				inertia = inertia == 0 ? 1e-4 : inertia * 10;
			}

			needsUpdate = inertia > 0;
		}

		bool TrySolve(double inertia)
		{
			foreach (Net net in nets) solution[net.LocalIndex] = net.Voltage;
			foreach (Transistor t in transistors)
			{
				t.IterationVbe = t.Vbe;
				t.IterationVbc = t.Vbc;
			}

			for (int iteration = 0; iteration < maxIterations; iteration++)
			{
				Array.Clear(matrix.Values);
				Array.Clear(rhs);
				StampLinearElements(inertia);
				for (int i = 0; i < transistors.Length; i++) StampTransistor(transistors[i], transistorSlots[i]);
				for (int i = 0; i < leds.Length; i++) StampLed(leds[i], ledSlots[i]);

				matrix.Factorize();
				matrix.Solve(rhs);

				double maxChange = 0;
				for (int i = 0; i < rhs.Length; i++)
				{
					if (!double.IsFinite(rhs[i])) return false;
					maxChange = Math.Max(maxChange, Math.Abs(rhs[i] - solution[i]));
					solution[i] = rhs[i];
				}

				bool limited = false;
				foreach (Transistor t in transistors)
				{
					if (t.IsDamaged) continue;
					double vb = VoltageOf(t.Base);
					t.IterationVbe = BC547Model.LimitJunctionVoltage(vb - solution[t.InternalEmitterIndex], t.IterationVbe, ref limited);
					t.IterationVbc = BC547Model.LimitJunctionVoltage(vb - VoltageOf(t.Collector), t.IterationVbc, ref limited);
				}

				if (!limited && iteration > 0 && maxChange < tolerance) return true;
			}

			return false;
		}

		double VoltageOf(Net net) => Owns(net) ? solution[net.LocalIndex] : net.Voltage;

		void StampLinearElements(double inertia)
		{
			for (int i = 0; i < nets.Length; i++)
			{
				Net net = nets[i];
				matrix.Values[netSlots[i]] += minConductance + net.DriveConductance + inertia;
				rhs[i] += net.DriveConductance * net.DriveVoltage + inertia * net.Voltage;
			}

			for (int i = 0; i < resistors.Length; i++)
			{
				Resistor r = resistors[i];
				double g = r.Conductance;
				int[] slots = resistorSlots[i];
				StampResistorEnd(r.NetA, r.NetB, slots[0], slots[1], g);
				StampResistorEnd(r.NetB, r.NetA, slots[3], slots[2], g);
			}
		}

		void StampResistorEnd(Net net, Net other, int slot, int slotOther, double g)
		{
			if (slot < 0) return;

			matrix.Values[slot] += g;
			if (slotOther >= 0)
			{
				matrix.Values[slotOther] -= g;
				return;
			}

			rhs[net.LocalIndex] += g * other.Voltage;
			if (!other.IsRail)
			{
				matrix.Values[slot] += g * boundaryDamping;
				rhs[net.LocalIndex] += g * boundaryDamping * net.Voltage;
			}
		}

		void StampLed(Led led, int[] slots)
		{
			// Linearize around the voltage of the previous iteration
			double voltage = VoltageOf(led.Anode) - VoltageOf(led.Cathode);
			(double current, double g) = led.Evaluate(voltage);
			double offset = current - g * voltage;

			StampEnd(led.Anode, led.Cathode, slots[0], slots[1], -offset);
			StampEnd(led.Cathode, led.Anode, slots[3], slots[2], offset);

			void StampEnd(Net net, Net other, int slot, int slotOther, double currentIntoNet)
			{
				if (slot < 0) return;

				matrix.Values[slot] += g;
				rhs[net.LocalIndex] += currentIntoNet;
				if (slotOther >= 0) matrix.Values[slotOther] -= g;
				else rhs[net.LocalIndex] += g * other.Voltage;
			}
		}

		void StampTransistor(Transistor t, int[] slots)
		{
			const int b = 0, c = 1, e = 2, ei = 3;

			// Ohmic resistance of the emitter
			const double ge = 1 / BC547Model.EmitterResistance;
			Add(e, e, ge);
			Add(ei, ei, ge);
			Add(e, ei, -ge);
			Add(ei, e, -ge);

			if (t.IsDamaged) return; // no longer conducts

			// Linearize around the voltages of the previous iteration
			double vbe = t.IterationVbe;
			double vbc = t.IterationVbc;
			BC547Model.OperatingPoint op = BC547Model.Evaluate(vbe, vbc);
			double baseOffset = op.BaseCurrent - op.BaseByVbe * vbe - op.BaseByVbc * vbc;
			double collectorOffset = op.CollectorCurrent - op.CollectorByVbe * vbe - op.CollectorByVbc * vbc;

			AddCurrent(b, 1, op.BaseByVbe, op.BaseByVbc, baseOffset);
			AddCurrent(c, 1, op.CollectorByVbe, op.CollectorByVbc, collectorOffset);
			AddCurrent(ei, -1, op.BaseByVbe + op.CollectorByVbe, op.BaseByVbc + op.CollectorByVbc, baseOffset + collectorOffset);

			void AddCurrent(int terminal, double sign, double byVbe, double byVbc, double offset)
			{
				Add(terminal, b, sign * (byVbe + byVbc));
				Add(terminal, ei, -sign * byVbe);
				Add(terminal, c, -sign * byVbc);
				int row = IndexOfTerminal(terminal);
				if (row >= 0) rhs[row] -= sign * offset;
			}

			void Add(int rowTerminal, int colTerminal, double g)
			{
				int slot = slots[rowTerminal * 4 + colTerminal];
				if (slot >= 0)
				{
					matrix.Values[slot] += g;
					return;
				}

				int row = IndexOfTerminal(rowTerminal);
				if (row >= 0) rhs[row] -= g * NetOfTerminal(colTerminal).Voltage;
			}

			int IndexOfTerminal(int terminal) => terminal == ei ? t.InternalEmitterIndex : IndexOf(NetOfTerminal(terminal));

			Net NetOfTerminal(int terminal) => terminal == b ? t.Base : terminal == c ? t.Collector : t.Emitter;
		}

		public void ApplySolution()
		{
			foreach (Transistor t in transistors)
			{
				t.Vbe = t.IterationVbe;
				t.Vbc = t.IterationVbc;
				BC547Model.OperatingPoint op = t.IsDamaged ? default : BC547Model.Evaluate(t.Vbe, t.Vbc);
				t.SetReadings(VoltageOf(t.Base), VoltageOf(t.Collector), VoltageOf(t.Emitter), op.BaseCurrent, op.CollectorCurrent);
			}

			foreach (Led led in leds) led.SetReadings(VoltageOf(led.Anode), VoltageOf(led.Cathode));

			foreach (Net net in nets)
			{
				double voltage = solution[net.LocalIndex];
				if (Math.Abs(voltage - net.Voltage) > tolerance) needsUpdate = true; // keep going until settled
				net.Voltage = voltage;
			}

			// The matrix still contains the (linearized) circuit, so inject a test current to measure the resistance of each net
			foreach (Net net in nets)
			{
				Array.Clear(rhs);
				rhs[net.LocalIndex] = 1;
				matrix.Solve(rhs);
				double resistance = rhs[net.LocalIndex];
				net.SetState(resistance is < 0 or > floatingResistance);
			}
		}
	}
}
