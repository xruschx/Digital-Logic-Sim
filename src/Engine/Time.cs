namespace DigitalLogicSimEvoMod.Engine
{
	// Timing info for the current frame. Updated by DigitalLogicSimEvoModHost at the start of each frame.
	public static class Time
	{
		public static int frameCount { get; private set; }
		public static float time { get; private set; }
		public static float deltaTime { get; private set; }

		static double timeAccumulator;

		public static void BeginFrame(double elapsedSeconds)
		{
			frameCount++;
			timeAccumulator += elapsedSeconds;
			time = (float)timeAccumulator;
			deltaTime = (float)elapsedSeconds;
		}
	}
}
