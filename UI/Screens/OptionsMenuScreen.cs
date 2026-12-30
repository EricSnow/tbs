using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TBS.Core.Localization;
using TBS.Core.Settings;
using TBS.UI.Layout;
using TBS.UI.Rendering;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	internal class OptionsMenuScreen : MenuScreen
	{
		private readonly MenuEntry _languageMenuEntry;
		private readonly MenuEntry _fullScreenMenuEntry;
		private readonly MenuEntry _resolutionMenuEntry;
		private readonly MenuEntry _applyMenuEntry;
		private readonly MenuEntry _showFpsMenuEntry;
		private readonly MenuEntry _showDebugInfoMenuEntry;
		private readonly MenuEntry _aiSpeedMenuEntry;
		private readonly MenuEntry _skinMenuEntry;

		private int _currentLanguage;
		private bool _showFps;
		private bool _showDebugInfo;
		private AISpeed _aiSpeed;
		private string _skin;
		// Full screen and resolution take effect only when applied and kept (#9).
		private readonly DisplayChoice _display;

		private readonly TbsGame _game;

		// A save error to show once the screen is up (set when the menus were rebuilt).
		private string _pendingSaveError;

		/// <param name="game">The game, whose display settings this screen changes.</param>
		public OptionsMenuScreen(TbsGame game) : this(game, null)
		{
		}

		/// <param name="game">The game, whose display settings this screen changes.</param>
		/// <param name="saveError">Why the settings couldn't be saved just before this screen was opened, or null.</param>
		public OptionsMenuScreen(TbsGame game, string saveError) : base(Strings.Options_Title)
		{
			_game = game ?? throw new ArgumentNullException(nameof(game));
			_pendingSaveError = saveError;

			var settings = new SettingsManager(game.Logging.CreateLogger<SettingsManager>()).Load<GeneralSettings>();
			_showFps = settings.ShowFps;
			_showDebugInfo = settings.ShowDebugInfo;
			_aiSpeed = settings.AISpeed;
			_skin = game.Skins.Exists(settings.Skin) ? settings.Skin : SkinStore.Default;
			_currentLanguage = IndexOf(Languages.Find(settings.Language));

			var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
			// In a window, start from its current size, which the user may have changed by dragging.
			var graphics = _game.GraphicsDeviceManager;
			var saved = graphics.IsFullScreen
				? new Point(settings.Width, settings.Height)
				: new Point(graphics.PreferredBackBufferWidth, graphics.PreferredBackBufferHeight);
			var resolutions = DisplayResolutions.ForDisplay(display.Width, display.Height, saved);
			_display = new DisplayChoice(resolutions, new DisplaySettings(graphics.IsFullScreen, saved));

			// Create our menu entries.
			_languageMenuEntry = new MenuEntry(string.Empty);
			_fullScreenMenuEntry = new MenuEntry(string.Empty);
			_resolutionMenuEntry = new MenuEntry(string.Empty);
			_applyMenuEntry = new MenuEntry(Strings.Options_Apply);
			_showFpsMenuEntry = new MenuEntry(string.Empty);
			_showDebugInfoMenuEntry = new MenuEntry(string.Empty);
			_aiSpeedMenuEntry = new MenuEntry(string.Empty);
			_skinMenuEntry = new MenuEntry(string.Empty);
			SetMenuEntryText();
			var newSkin = new MenuEntry(Strings.Options_NewSkin);
			var openSkins = new MenuEntry(Strings.Options_OpenSkinsFolder);
			var keyBindings = new MenuEntry(Strings.Options_KeyBindings);
			var reset = new MenuEntry(Strings.Options_ResetDefaults);
			var back = new MenuEntry(Strings.Common_Back);

			// Hook up menu event handlers.
			_languageMenuEntry.Selected += LanguageMenuEntrySelected;
			_fullScreenMenuEntry.Selected += FullScreenMenuEntrySelected;
			_resolutionMenuEntry.Selected += ResolutionMenuEntrySelected;
			_applyMenuEntry.Selected += ApplyMenuEntrySelected;
			_showFpsMenuEntry.Selected += ShowFpsMenuEntrySelected;
			_showDebugInfoMenuEntry.Selected += ShowDebugInfoMenuEntrySelected;
			_aiSpeedMenuEntry.Selected += AISpeedMenuEntrySelected;
			_skinMenuEntry.Selected += SkinMenuEntrySelected;
			newSkin.Selected += NewSkinMenuEntrySelected;
			openSkins.Selected += OpenSkinsMenuEntrySelected;
			keyBindings.Selected += (sender, e) => ScreenManager.AddScreen(new KeyBindingsScreen(_game), e.PlayerIndex);
			reset.Selected += ResetMenuEntrySelected;
			back.Selected += OnCancel;

			// Add entries to the menu.
			MenuEntries.Add(_languageMenuEntry);
			MenuEntries.Add(_fullScreenMenuEntry);
			MenuEntries.Add(_resolutionMenuEntry);
			MenuEntries.Add(_applyMenuEntry);
			MenuEntries.Add(_showFpsMenuEntry);
			MenuEntries.Add(_showDebugInfoMenuEntry);
			MenuEntries.Add(_aiSpeedMenuEntry);
			MenuEntries.Add(_skinMenuEntry);
			MenuEntries.Add(newSkin);
			MenuEntries.Add(openSkins);
			MenuEntries.Add(keyBindings);
			MenuEntries.Add(reset);
			MenuEntries.Add(back);
		}

		/// <summary>Draws the entries smaller when the window is too low for all of them.</summary>
		protected override void UpdateMenuEntryLocations()
		{
			var scale = MenuFit.Scale(MenuEntries.Count, ScreenManager.Font.LineSpacing, FirstEntryY, ScreenManager.GraphicsDevice.Viewport.Height);
			foreach (var entry in MenuEntries)
				entry.Scale = scale;
			base.UpdateMenuEntryLocations();
		}

		/// <summary>
		/// Saves the settings when leaving the screen, whether by "Back" or by Escape.
		/// </summary>
		protected override void OnCancel(PlayerIndex playerIndex)
		{
			ReportSaveError(SaveSettings(), playerIndex);
			base.OnCancel(playerIndex);
		}

		public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
		{
			base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
			if (_pendingSaveError != null)
			{
				ReportSaveError(_pendingSaveError, ControllingPlayer ?? PlayerIndex.One);
				_pendingSaveError = null;
			}
		}

		/// <summary>Tells the player their settings couldn't be saved, if <paramref name="error"/> is set.</summary>
		void ReportSaveError(string error, PlayerIndex playerIndex)
		{
			if (error != null)
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Settings_SaveFailed, error), false), playerIndex);
		}

		/// <summary>
		/// Saves the choices on this screen. Display settings are saved only once the
		/// player has kept them; ones chosen but not applied are dropped. The skin is
		/// used from here on, so that going through the skins doesn't load each of them.
		/// </summary>
		/// <returns>Null, or why the settings couldn't be saved.</returns>
		string SaveSettings()
		{
			var manager = new SettingsManager(_game.Logging.CreateLogger<SettingsManager>());
			var settings = manager.Load<GeneralSettings>();
			settings.Fullscreen = _display.Accepted.FullScreen;
			settings.Width = _display.Accepted.Resolution.X;
			settings.Height = _display.Accepted.Resolution.Y;
			settings.Language = Languages.Available[_currentLanguage].CultureName;
			settings.ShowFps = _showFps;
			settings.ShowDebugInfo = _showDebugInfo;
			settings.AISpeed = _aiSpeed;
			settings.Skin = _skin;
			_game.ChooseSkin(_skin);
			manager.TrySave(settings, out var error);
			return error;
		}

		void ResetMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			var confirm = new MessageBoxScreen(Strings.Options_ResetConfirm);
			confirm.Accepted += ConfirmResetAccepted;
			ScreenManager.AddScreen(confirm, e.PlayerIndex);
		}

		/// <summary>
		/// Puts every option back to its default (including the window size and
		/// position and the key bindings), applies them, and reopens Options in the
		/// default language.
		/// </summary>
		void ConfirmResetAccepted(object sender, PlayerIndexEventArgs e)
		{
			var defaults = new GeneralSettings();
			new SettingsManager(_game.Logging.CreateLogger<SettingsManager>()).TrySave(defaults, out var error);
			Languages.Apply(defaults.Language);
			_game.ChooseSkin(defaults.Skin);
			_game.KeyBindings.RestoreDefaults();
			_game.ApplyDisplaySettings(defaults.Fullscreen, defaults.Width, defaults.Height);

			LoadingScreen.Load(ScreenManager, false, null,
				new BackgroundScreen(), new MainMenuScreen(), new OptionsMenuScreen(_game, error));
		}

		void LanguageMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			_currentLanguage = (_currentLanguage + 1) % Languages.Available.Count;
			var error = SaveSettings();
			Languages.Apply(Languages.Available[_currentLanguage].CultureName);

			// Every screen reads its text when it is created, so rebuild the menus
			// (keeping the Options screen open) to show them in the new language.
			LoadingScreen.Load(ScreenManager, false, null,
				new BackgroundScreen(), new MainMenuScreen(), new OptionsMenuScreen(_game, error));
		}

		static int IndexOf(Language language)
		{
			for (var i = 0; i < Languages.Available.Count; ++i)
				if (Languages.Available[i] == language)
					return i;
			return 0;
		}

		void ResolutionMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			_display.StepResolution(1);
			SetMenuEntryText();
		}

		/// <summary>Left and Right also change the full screen, resolution, AI speed and skin choices.</summary>
		protected override void OnChangeEntry(int entryIndex, int step)
		{
			var entry = MenuEntries[entryIndex];
			if (entry == _fullScreenMenuEntry)
				_display.ToggleFullScreen();
			else if (entry == _resolutionMenuEntry)
				_display.StepResolution(step);
			else if (entry == _aiSpeedMenuEntry)
				StepAISpeed(step);
			else if (entry == _skinMenuEntry)
				_skin = _game.Skins.Next(_skin, step);
			else
				return;
			SetMenuEntryText();
		}

		/// <summary>
		/// Shows the chosen full screen and resolution settings, and asks the player
		/// to keep them, in case they don't display on the monitor.
		/// </summary>
		void ApplyMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (!_display.Apply())
				return;
			ApplyDisplaySettings(_display.Chosen);

			var confirm = new DisplayConfirmScreen();
			confirm.Accepted += DisplayConfirmAccepted;
			confirm.Cancelled += DisplayConfirmCancelled;
			ScreenManager.AddScreen(confirm, e.PlayerIndex);
		}

		void DisplayConfirmAccepted(object sender, PlayerIndexEventArgs e)
		{
			_display.Keep();
			ReportSaveError(SaveSettings(), e.PlayerIndex);
		}

		/// <summary>Goes back to the previous display settings: the player chose to, or didn't answer in time.</summary>
		void DisplayConfirmCancelled(object sender, PlayerIndexEventArgs e)
		{
			_display.Revert();
			ApplyDisplaySettings(_display.Accepted);
			SetMenuEntryText();
		}

		void ShowFpsMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			_showFps = !_showFps;
			SetMenuEntryText();
		}

		void ShowDebugInfoMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			_showDebugInfo = !_showDebugInfo;
			SetMenuEntryText();
		}

		void AISpeedMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			StepAISpeed(1);
			SetMenuEntryText();
		}

		/// <summary>Instant, Fast, Normal, then Instant again (wrapping both ways).</summary>
		void StepAISpeed(int step)
		{
			var speeds = (AISpeed[])Enum.GetValues(typeof(AISpeed));
			_aiSpeed = speeds[Cycle.Step(Array.IndexOf(speeds, _aiSpeed), step, 0, speeds.Length - 1)];
		}

		/// <summary>The game's own art, then each of the player's skins (#139).</summary>
		void SkinMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			_skin = _game.Skins.Next(_skin, 1);
			SetMenuEntryText();
		}

		void NewSkinMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			ScreenManager.AddScreen(new NewSkinScreen(_game), e.PlayerIndex);
		}

		void OpenSkinsMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			try
			{
				_game.Skins.CreateDirectory();
				NativeMethods.OpenFolder(_game.Skins.Directory);
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is Win32Exception)
			{
				_game.Logging.CreateLogger<OptionsMenuScreen>().LogWarning(ex, "The skins folder {Directory} couldn't be opened", _game.Skins.Directory);
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Error_OpenSkinsFolder, ex.Message), false), e.PlayerIndex);
			}
		}

		void FullScreenMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			_display.ToggleFullScreen();
			SetMenuEntryText();
		}

		void ApplyDisplaySettings(DisplaySettings display)
		{
			_game.ApplyDisplaySettings(display.FullScreen, display.Resolution.X, display.Resolution.Y);
		}

		void SetMenuEntryText()
		{
			_languageMenuEntry.Text = string.Format(Strings.Options_Language, Languages.Available[_currentLanguage].DisplayName);
			var display = _display.Chosen;
			_fullScreenMenuEntry.Text = string.Format(Strings.Options_FullScreen, display.FullScreen ? Strings.Common_Yes : Strings.Common_No);
			_resolutionMenuEntry.Text = string.Format(Strings.Options_Resolution, display.Resolution.X, display.Resolution.Y);
			_showFpsMenuEntry.Text = string.Format(Strings.Options_ShowFps, _showFps ? Strings.Common_Yes : Strings.Common_No);
			_showDebugInfoMenuEntry.Text = string.Format(Strings.Options_ShowDebugInfo, _showDebugInfo ? Strings.Common_Yes : Strings.Common_No);
			_aiSpeedMenuEntry.Text = string.Format(Strings.Options_AISpeed, DisplayNames.AISpeed(_aiSpeed));
			_skinMenuEntry.Text = string.Format(Strings.Options_Skin, _skin == SkinStore.Default ? Strings.Options_SkinDefault : _skin);
		}
	}
}
