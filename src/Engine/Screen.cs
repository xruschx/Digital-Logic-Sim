using System;

namespace DigitalLogicSimEvoMod.Engine
{
	// Note: values are saved in the app settings file
	public enum FullScreenMode
	{
		ExclusiveFullScreen = 0,
		FullScreenWindow = 1,
		MaximizedWindow = 2,
		Windowed = 3
	}

	public static class Screen
	{
		public static event Action<int, int, FullScreenMode> ResolutionChangeRequested;

		// Size of the render area in pixels
		public static int width { get; private set; } = 1;
		public static int height { get; private set; } = 1;

		// Size of the window in desktop units. Differs from the size in pixels on high-dpi (retina) displays.
		public static int windowWidth { get; private set; } = 1;
		public static int windowHeight { get; private set; } = 1;

		public static FullScreenMode fullScreenMode { get; private set; } = FullScreenMode.Windowed;

		public static Vector2 Size => new(width, height);

		// Size is given in desktop units (ignored when not in windowed mode)
		public static void SetResolution(int width, int height, FullScreenMode mode)
		{
			fullScreenMode = mode;
			ResolutionChangeRequested?.Invoke(width, height, mode);
		}

		public static void NotifySizeChanged(int windowWidth, int windowHeight, int pixelWidth, int pixelHeight)
		{
			Screen.windowWidth = Math.Max(1, windowWidth);
			Screen.windowHeight = Math.Max(1, windowHeight);
			width = Math.Max(1, pixelWidth);
			height = Math.Max(1, pixelHeight);
		}
	}
}
