using System;
using System.Collections.Generic;
using System.Linq;

namespace DigitalLogicSimEvoMod.Simulation.Electrical
{
	// Sparse system of linear equations. The structure (which must be symmetric) is analysed once, after which the system can be
	// solved repeatedly for different values without allocating.
	public sealed class SparseMatrix
	{
		const double minPivot = 1e-15;

		public readonly double[] Values;
		public readonly int Size;

		readonly Dictionary<long, int> slots = [];
		readonly int[] order; // unknowns in the order in which they're eliminated
		readonly int[][] neighbours; // by elimination step: the unknowns that are still remaining, and share an equation with the eliminated one
		readonly int[] diagonal; // slot, by unknown
		readonly int[][] upper; // slots of [eliminated, neighbour]
		readonly int[][] lower; // slots of [neighbour, eliminated]
		readonly int[][] updates; // slots of [neighbour i, neighbour j]

		public SparseMatrix(int size, IEnumerable<(int a, int b)> connections)
		{
			Size = size;
			order = new int[size];
			neighbours = new int[size][];
			upper = new int[size][];
			lower = new int[size][];
			updates = new int[size][];

			HashSet<int>[] adjacency = new HashSet<int>[size];
			for (int i = 0; i < size; i++) adjacency[i] = [];
			foreach ((int a, int b) in connections)
			{
				if (a == b) continue;
				adjacency[a].Add(b);
				adjacency[b].Add(a);
			}

			diagonal = new int[size];
			for (int i = 0; i < size; i++) diagonal[i] = AddSlot(i, i);

			// Always eliminate the unknown with the fewest connections next, since this creates few new non-zero entries
			PriorityQueue<int, int> queue = new();
			for (int i = 0; i < size; i++) queue.Enqueue(i, adjacency[i].Count);
			bool[] eliminated = new bool[size];

			for (int step = 0; step < size;)
			{
				queue.TryDequeue(out int k, out int degree);
				if (eliminated[k] || degree != adjacency[k].Count) continue; // outdated entry

				eliminated[k] = true;
				int[] remaining = adjacency[k].ToArray();
				foreach (int i in remaining)
				{
					adjacency[i].Remove(k);
					foreach (int j in remaining)
					{
						if (i != j) adjacency[i].Add(j);
					}
				}

				foreach (int i in remaining) queue.Enqueue(i, adjacency[i].Count);

				order[step] = k;
				neighbours[step] = remaining;
				upper[step] = Array.ConvertAll(remaining, i => AddSlot(k, i));
				lower[step] = Array.ConvertAll(remaining, i => AddSlot(i, k));
				updates[step] = remaining.SelectMany(i => remaining.Select(j => AddSlot(i, j))).ToArray();
				step++;
			}

			Values = new double[slots.Count];
		}

		// Index into the values array for the given row and column (which must have been declared as connected)
		public int GetSlot(int row, int col) => slots[Key(row, col)];

		int AddSlot(int row, int col)
		{
			slots.TryAdd(Key(row, col), slots.Count);
			return slots[Key(row, col)];
		}

		long Key(int row, int col) => (long)row * Size + col;

		// Replace values with their LU decomposition
		public void Factorize()
		{
			for (int step = 0; step < Size; step++)
			{
				ref double pivot = ref Values[diagonal[order[step]]];
				if (Math.Abs(pivot) < minPivot) pivot = minPivot;

				int[] row = upper[step];
				int[] col = lower[step];
				int[] targets = updates[step];

				for (int i = 0; i < col.Length; i++)
				{
					double factor = Values[col[i]] / pivot;
					Values[col[i]] = factor;
					if (factor == 0) continue;

					for (int j = 0; j < row.Length; j++)
					{
						Values[targets[i * row.Length + j]] -= factor * Values[row[j]];
					}
				}
			}
		}

		// Replace right hand side with the solution (matrix must have been factorized)
		public void Solve(double[] x)
		{
			for (int step = 0; step < Size; step++)
			{
				double value = x[order[step]];
				if (value == 0) continue;
				int[] rows = neighbours[step];
				for (int i = 0; i < rows.Length; i++) x[rows[i]] -= Values[lower[step][i]] * value;
			}

			for (int step = Size - 1; step >= 0; step--)
			{
				int k = order[step];
				double value = x[k];
				int[] cols = neighbours[step];
				for (int i = 0; i < cols.Length; i++) value -= Values[upper[step][i]] * x[cols[i]];
				x[k] = value / Values[diagonal[k]];
			}
		}
	}
}
