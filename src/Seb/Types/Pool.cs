using System;
using System.Collections.Generic;

namespace DigitalLogicSimEvoMod.Seb.Types
{
	public class Pool<T> where T : new()
	{
		readonly Queue<T> available;
		readonly HashSet<T> inUse;


		public Pool()
		{
			available = new Queue<T>();
			inUse = [];
		}


		bool HasAvailable() => available.Count > 0;

		T GetNextAvailable()
		{
			T pooledItem = available.Dequeue();
			inUse.Add(pooledItem);
			return pooledItem;
		}

		public T GetNextAvailableOrCreate()
		{
			if (HasAvailable())
			{
				return GetNextAvailable();
			}

			T newItem = new();

			inUse.Add(newItem);
			return newItem;
		}

		public void Return(T item)
		{
			available.Enqueue(item);
			inUse.Remove(item);
		}
	}
}