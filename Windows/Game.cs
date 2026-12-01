using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TBS.Screens;
using TBS.Localization;
using System.Diagnostics.CodeAnalysis;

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
}
