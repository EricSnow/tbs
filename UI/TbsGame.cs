using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TBS.Core.Localization;
using TBS.Core.Settings;
using TBS.UI.Input;
using TBS.UI.Rendering;
using TBS.UI.ScreenManagement;
using TBS.UI.Screens;

namespace TBS.UI
{
	[ExcludeFromCodeCoverage(Justification = "The MonoGame host; needs a window and a graphics device.")]
	internal class TbsGame : Game
	{
		public GraphicsDeviceManager GraphicsDeviceManager;

		private readonly GeneralSettings _settings;
		private readonly ILogger<TbsGame> _log;

		/// <summary>Creates the game's loggers; owned and disposed by <see cref="Program"/>.</summary>
		public ILoggerFactory Logging { get; }

		private readonly ArtManifest _artManifest = ArtManifest.Load();

		/// <summary>The pictures any screen may use, kept as long as the game runs.</summary>
		public ArtLibrary SharedArt { get; private set; }

		// By preloading any assets used by UI rendering, we avoid framerate glitches
		// when they suddenly need to be loaded in the middle of a menu transition.
		static readonly string[] PreloadAssets =
		{
			"Menu/Gradient"
		};

		/// <summary>
		/// The main game constructor.
		/// </summary>
		public TbsGame(ILoggerFactory logging)
		{
			Logging = logging;
			_log = logging.CreateLogger<TbsGame>();

			// Mouse and keyboard input are ignored while the window doesn't have focus.
			var activity = new Input.GameActivity(this);
			MouseTracker.Initialize(activity);
			KeyboardTracker.Initialize(activity);

			Content.RootDirectory = "Content";

			_settings = new SettingsManager(logging.CreateLogger<SettingsManager>()).Load<GeneralSettings>();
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

			KeyboardTracker.Get().Attach(Window);

			// Create the screen manager component
			var screenManager = new ScreenManager(this);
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
			var position = WindowPlacement.StartPosition(_settings, new Point(_settings.Width, _settings.Height),
				new Rectangle(0, 0, display.Width, display.Height), point => NativeMethods.IsOnAMonitor(point, _log));
			if (position.HasValue)
				Window.Position = position.Value;

			// The screens load their pictures in base.Initialize.
			SharedArt = CreateArtLibrary();
			base.Initialize();
		}

		/// <summary>An art library for one screen, which disposes it when it closes.</summary>
		public ArtLibrary CreateArtLibrary() => new ArtLibrary(GraphicsDevice, _artManifest);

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
				WindowPlacement.Remember(new SettingsManager(Logging.CreateLogger<SettingsManager>()), GraphicsDeviceManager.IsFullScreen,
					GraphicsDeviceManager.PreferredBackBufferWidth, GraphicsDeviceManager.PreferredBackBufferHeight,
					Window.Position);
			}
			catch (System.Exception e)
			{
				// Not being able to save the size must not stop the game from closing.
				_log.LogWarning(e, "The window size and position couldn't be saved");
			}
		}

		/// <summary>
		/// Loads graphics content.
		/// </summary>
		protected override void LoadContent()
		{
			foreach (var asset in PreloadAssets)
			{
				SharedArt.Texture(asset);
			}
		}

		/// <summary>
		/// Disposes the shared pictures when the game closes.
		/// </summary>
		protected override void UnloadContent()
		{
			SharedArt?.Dispose();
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
}
