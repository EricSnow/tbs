using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TBS.Screens;
using TBS.Localization;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace TBS
{
	[ExcludeFromCodeCoverage(Justification = "The MonoGame host; needs a window and a graphics device.")]
	public class GameStateManagementGame : Game
	{
		public GraphicsDeviceManager GraphicsDeviceManager;

		private readonly Settings.GeneralSettings _settings;

		// By preloading any assets used by UI rendering, we avoid framerate glitches
		// when they suddenly need to be loaded in the middle of a menu transition.
		static readonly string[] PreloadAssets =
		{
			"Menu/Gradient"
		};

		/// <summary>
		/// The main game constructor.
		/// </summary>
		public GameStateManagementGame()
		{
			Static.Game = this;
			Content.RootDirectory = "Content";

			_settings = new Settings.SettingsManager().Load<Settings.GeneralSettings>();
			Languages.Apply(_settings.Language);

			GraphicsDeviceManager = new GraphicsDeviceManager(this)
			{
				PreferredBackBufferWidth = _settings.Width,
				PreferredBackBufferHeight = _settings.Height,
				// Borderless "windowed" full screen rather than an exclusive display mode change.
				HardwareModeSwitch = false,
				IsFullScreen = _settings.Fullscreen,
				SynchronizeWithVerticalRetrace = false
			};
			IsFixedTimeStep = true;
			IsMouseVisible = true;

			// The window can be resized by dragging its edges; the screens re-fit to it.
			Window.AllowUserResizing = true;
			Window.ClientSizeChanged += OnClientSizeChanged;
			Exiting += (sender, args) => RememberWindowPlacement();

			Clavier.Get().Attach(Window);

			// Create the screen manager component
			var screenManager = new ScreenManager.ScreenManager(this);
			Components.Add(screenManager);

			// Activate the first screens.
			screenManager.AddScreen(new BackgroundScreen(), null);
			screenManager.AddScreen(new MainMenuScreen(), null);
		}

		protected override void Initialize()
		{
			// The graphics device exists at this point, so the display size is known.
			ApplyDisplaySettings(_settings.Fullscreen, _settings.Width, _settings.Height);

			// Reopen where the window was last time, if that is still on a monitor.
			var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
			var position = Settings.WindowPlacement.StartPosition(_settings, new Point(_settings.Width, _settings.Height),
				new Rectangle(0, 0, display.Width, display.Height), NativeMethods.IsOnAMonitor);
			if (position.HasValue)
				Window.Position = position.Value;

			base.Initialize();
		}

		/// <summary>
		/// Switches between windowed mode at the given size and borderless full screen
		/// at the desktop resolution of the current display.
		/// </summary>
		public void ApplyDisplaySettings(bool fullscreen, int windowedWidth, int windowedHeight)
		{
			var displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;

			GraphicsDeviceManager.HardwareModeSwitch = false;
			GraphicsDeviceManager.IsFullScreen = fullscreen;
			GraphicsDeviceManager.PreferredBackBufferWidth = fullscreen ? displayMode.Width : windowedWidth;
			GraphicsDeviceManager.PreferredBackBufferHeight = fullscreen ? displayMode.Height : windowedHeight;
			GraphicsDeviceManager.ApplyChanges();
		}

		private bool _resizing;

		/// <summary>
		/// Matches the back buffer to the window after the user resizes it.
		/// </summary>
		private void OnClientSizeChanged(object sender, System.EventArgs e)
		{
			var size = Window.ClientBounds;
			if (_resizing || GraphicsDeviceManager.IsFullScreen || size.Width <= 0 || size.Height <= 0
				|| (size.Width == GraphicsDeviceManager.PreferredBackBufferWidth && size.Height == GraphicsDeviceManager.PreferredBackBufferHeight))
				return;

			// ApplyChanges can raise ClientSizeChanged again.
			_resizing = true;
			try
			{
				GraphicsDeviceManager.PreferredBackBufferWidth = size.Width;
				GraphicsDeviceManager.PreferredBackBufferHeight = size.Height;
				GraphicsDeviceManager.ApplyChanges();
			}
			finally
			{
				_resizing = false;
			}
		}

		/// <summary>
		/// Saves the window size and position when the game closes, so it reopens
		/// the same way.
		/// </summary>
		private void RememberWindowPlacement()
		{
			try
			{
				Settings.WindowPlacement.Remember(new Settings.SettingsManager(), GraphicsDeviceManager.IsFullScreen,
					GraphicsDeviceManager.PreferredBackBufferWidth, GraphicsDeviceManager.PreferredBackBufferHeight,
					Window.Position);
			}
			catch (System.Exception)
			{
				// Not being able to save the size must not stop the game from closing.
			}
		}

		/// <summary>
		/// Loads graphics content.
		/// </summary>
		protected override void LoadContent()
		{
			foreach (var asset in PreloadAssets)
			{
				Content.Load<object>(asset);
			}
		}

		/// <summary>
		/// This is called when the game should draw itself.
		/// </summary>
		protected override void Draw(GameTime gameTime)
		{
			GraphicsDevice.Clear(Color.Black);
			base.Draw(gameTime);
		}
	}

	[ExcludeFromCodeCoverage(Justification = "Calls Windows.")]
	internal static class NativeMethods
	{
		[StructLayout(LayoutKind.Sequential)]
		private struct NativePoint
		{
			public int X;
			public int Y;
		}

		private const uint MonitorDefaultToNull = 0;

		[DllImport("user32.dll")]
		private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);

		/// <summary>Whether a desktop point is on any connected monitor.</summary>
		public static bool IsOnAMonitor(Point point)
		{
			try
			{
				return MonitorFromPoint(new NativePoint { X = point.X, Y = point.Y }, MonitorDefaultToNull) != IntPtr.Zero;
			}
			catch (Exception)
			{
				return false;
			}
		}
	}
}
