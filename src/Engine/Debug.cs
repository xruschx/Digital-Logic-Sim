using System;

namespace DigitalLogicSimEvoMod.Engine
{
	public static class Debug
	{
		public static void Log(object message) => Console.WriteLine(message);
		public static void LogError(object message) => Console.Error.WriteLine("[Error] " + message);

		// Logs message if condition is false (does not interrupt execution)
		public static void Assert(bool condition, string message = "")
		{
			if (!condition) LogError("Assertion failed: " + message + Environment.NewLine + Environment.StackTrace);
		}
	}
}
