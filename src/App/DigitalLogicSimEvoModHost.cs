using System;
using DigitalLogicSimEvoMod.Audio;
using DigitalLogicSimEvoMod.Interaction;
using DigitalLogicSimEvoMod.Engine;
using DigitalLogicSimEvoMod.Graphics.UI;
using DigitalLogicSimEvoMod.Graphics.UI.Menus;
using DigitalLogicSimEvoMod.Graphics.World;
using DigitalLogicSimEvoMod.Platform;
using DigitalLogicSimEvoMod.Projects;
using DigitalLogicSimEvoMod.Seb.Helpers;
using DigitalLogicSimEvoMod.Seb.Helpers.Input;
using DigitalLogicSimEvoMod.Simulation;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Color = DigitalLogicSimEvoMod.Engine.Color;

namespace DigitalLogicSimEvoMod.App
{
	// Owns the window, and drives the main loop
	public class DigitalLogicSimEvoModHost : Game
	{
		static DigitalLogicSimEvoModHost instance;

		readonly GraphicsDeviceManager graphics;
		readonly string startupProject;
		readonly string startupChip;
		AudioPlayer audioPlayer;
		bool exitConfirmed;

		public static Vector2Int DisplayResolution
		{
			get
			{
				DisplayMode mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
				return new Vector2Int(mode.Width, mode.Height);
			}
		}

		public DigitalLogicSimEvoModHost(string startupProject = null, string startupChip = null)
		{
			instance = this;
			this.startupProject = startupProject;
			this.startupChip = startupChip ?? string.Empty;

			graphics = new GraphicsDeviceManager(this)
			{
				GraphicsProfile = GraphicsProfile.HiDef,
				PreferredBackBufferWidth = 1280,
				PreferredBackBufferHeight = 720,
				PreferredDepthStencilFormat = DepthFormat.None,
				SynchronizeWithVerticalRetrace = true
			};

			IsFixedTimeStep = false; // run exactly one update per rendered frame
			IsMouseVisible = true;
			Window.AllowUserResizing = true;
			Window.Title = "Digital Logic Sim Evo Mod";
		}

		public static void SetVSync(bool enabled)
		{
			instance.graphics.SynchronizeWithVerticalRetrace = enabled;
			// The above only takes effect once the display settings are applied, which would also reset the size of the window
			_ = Sdl.SDL_GL_SetSwapInterval(enabled ? 1 : 0);
		}

		protected override void LoadContent()
		{
			MacHighDpi.Enable(Window.Handle);
			MacMenu.RemoveQuitShortcut();
			UpdateScreenSize();
			InputState.Init(Window);

			Screen.ResolutionChangeRequested += ApplyResolution;
			AppInfo.QuitRequested += ExitWithoutConfirmation;

			Seb.SebVis.Draw.Init(GraphicsDevice);
			ResetStatics();

			AudioState audioState = new();
			audioPlayer = new AudioPlayer(audioState);

			Main.Init(audioState);

			if (string.IsNullOrEmpty(startupProject)) Main.LoadMainMenu();
			else Main.CreateOrLoadProject(startupProject, startupChip);
		}

		protected override void Update(GameTime gameTime)
		{
			UpdateScreenSize();
			Time.BeginFrame(gameTime.ElapsedGameTime.TotalSeconds);
			InputState.BeginFrame();
			Seb.SebVis.Draw.BeginFrame();

			if (AppInfo.IsDebugBuild) DebugUpdate();

			Main.Update();
			audioPlayer.Update();

			base.Update(gameTime);
		}

		protected override void Draw(GameTime gameTime)
		{
			Color background = Camera.main.backgroundColor;
			GraphicsDevice.Clear(new Microsoft.Xna.Framework.Color(background.r, background.g, background.b));
			Seb.SebVis.Draw.Render();

			base.Draw(gameTime);
		}

		void ExitWithoutConfirmation()
		{
			exitConfirmed = true;
			Exit();
		}

		protected override void OnExiting(object sender, ExitingEventArgs args)
		{
			// Window is being closed by the user, so ask for confirmation first
			if (!exitConfirmed)
			{
				args.Cancel = true;
				Sdl.ShowWindowIfMinimized(Window.Handle); // (can be closed from the taskbar)
				ExitConfirmationPopup.Open();
				return;
			}

			Project.ActiveProject?.NotifyExit();
			audioPlayer?.Dispose();
			base.OnExiting(sender, args);
		}

		// Keep track of the current window size, and make sure that the backbuffer matches it.
		// This is checked every frame since it can change due to the user resizing the window, or moving it to a different display
		void UpdateScreenSize()
		{
			Sdl.SDL_GetWindowSize(Window.Handle, out int windowWidth, out int windowHeight);
			double scale = MacHighDpi.GetScale();
			int pixelWidth = Math.Max(1, (int)Math.Round(windowWidth * scale));
			int pixelHeight = Math.Max(1, (int)Math.Round(windowHeight * scale));

			PresentationParameters pp = GraphicsDevice.PresentationParameters;
			Viewport viewport = GraphicsDevice.Viewport;
			bool sizeChanged = pp.BackBufferWidth != pixelWidth || pp.BackBufferHeight != pixelHeight;

			if (sizeChanged || viewport.Width != pixelWidth || viewport.Height != pixelHeight)
			{
				pp.BackBufferWidth = pixelWidth;
				pp.BackBufferHeight = pixelHeight;
				GraphicsDevice.Viewport = new Viewport(0, 0, pixelWidth, pixelHeight);
				GraphicsDevice.ScissorRectangle = new Rectangle(0, 0, pixelWidth, pixelHeight);
				MacHighDpi.UpdateContext();
			}

			Screen.NotifySizeChanged(windowWidth, windowHeight, pixelWidth, pixelHeight);
		}

		void ApplyResolution(int width, int height, FullScreenMode mode)
		{
			// (note: the user can maximize or restore the window at any time)
			if (Sdl.IsWindowMaximized(Window.Handle))
			{
				if (mode is FullScreenMode.MaximizedWindow && !graphics.IsFullScreen) return;

				// Changing the size of a maximized window would leave it in a broken state (smaller, but still regarded as maximized)
				Sdl.SDL_RestoreWindow(Window.Handle);
			}

			// Make sure that window fits on the display (while preserving the aspect ratio)
			if (mode is FullScreenMode.Windowed or FullScreenMode.MaximizedWindow)
			{
				int displayIndex = Math.Max(0, Sdl.SDL_GetWindowDisplayIndex(Window.Handle));
				if (Sdl.SDL_GetDisplayUsableBounds(displayIndex, out Sdl.Rect usable) == 0 && usable is { w: > 0, h: > 0 })
				{
					float fitScale = Math.Min(1, Math.Min(usable.w / (float)width, usable.h / (float)height));
					width = (int)(width * fitScale);
					height = (int)(height * fitScale);
				}
			}

			graphics.PreferredBackBufferWidth = width;
			graphics.PreferredBackBufferHeight = height;
			graphics.HardwareModeSwitch = mode is FullScreenMode.ExclusiveFullScreen;
			graphics.IsFullScreen = mode is FullScreenMode.ExclusiveFullScreen or FullScreenMode.FullScreenWindow;
			graphics.ApplyChanges();

			if (mode is FullScreenMode.MaximizedWindow)
			{
				Sdl.SDL_MaximizeWindow(Window.Handle);
			}

			UpdateScreenSize();
		}

		static void ResetStatics()
		{
			Simulator.Reset();
			UIDrawer.Reset();
			InteractionState.Reset();
			CameraController.Reset();
			WorldDrawer.Reset();
		}

		// Log the state of the pin under the mouse when alt+enter is pressed
		static void DebugUpdate()
		{
			if (!InputHelper.AltIsHeld || !InputHelper.IsKeyDownThisFrame(KeyCode.Return)) return;
			if (InteractionState.PinUnderMouse == null) return;

			SimPin simPin = Project.ActiveProject.rootSimChip.GetSimPinFromAddress(InteractionState.PinUnderMouse.Address);
			string bitString = StringHelper.CreateBinaryString(PinState.GetBitStates(simPin.State), true);
			string triStateString = StringHelper.CreateBinaryString(PinState.GetTristateFlags(simPin.State), true);

			string displayString = "";
			for (int i = 0; i < bitString.Length; i++)
			{
				if (triStateString[i] == '1') displayString += bitString[i] == '1' ? "?" : "x";
				else displayString += bitString[i];
			}

			Debug.Log($"Pin state: {displayString}");
		}
	}
}
