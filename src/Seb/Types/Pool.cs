using System.Collections.Generic;

namespace DigitalLogicSimEvoMod.Seb.Types
{
	public class Pool<T> where T : new()
	{
		readonly Queue<T> available = [];

		public T GetNextAvailableOrCreate() => available.TryDequeue(out T item) ? item : new T();

		public void Return(T item) => available.Enqueue(item);
	}
}
