using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TBS.Localization;

namespace TBS.Screens
{
	internal class OptionsMenuScreen : MenuScreen
	{
		private readonly MenuEntry _languageMenuEntry;
		private readonly MenuEntry _fullScreenMenuEntry;
		private readonly MenuEntry _resolutionMenuEntry;
		private readonly MenuEntry _showFpsMenuEntry;
		private readonly MenuEntry _showDebugInfoMenuEntry;

		private int _currentLanguage;
		private bool _fullScreen;
		private int _currentResolution;
		private bool _showFps;
		private bool _showDebugInfo;
		private readonly List<Point> _resolutions;

		public OptionsMenuScreen() : base(Strings.Options_Title)
		{
			var settings = new Settings.SettingsManager().Load<Settings.GeneralSettings>();
			_fullScreen = settings.Fullscreen;
			_showFps = settings.ShowFps;
			_showDebugInfo = settings.ShowDebugInfo;
			_currentLanguage = IndexOf(Languages.Find(settings.Language));

			var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
			// In a window, start from its current size, which the user may have changed by dragging.
			var graphics = Static.Game.GraphicsDeviceManager;
			var saved = graphics.IsFullScreen
				? new Point(settings.Width, settings.Height)
				: new Point(graphics.PreferredBackBufferWidth, graphics.PreferredBackBufferHeight);
			_resolutions = DisplayResolutions.ForDisplay(display.Width, display.Height, saved);
			_currentResolution = _resolutions.IndexOf(saved);

			// Create our menu entries.
			_languageMenuEntry = new MenuEntry(string.Empty);
			_fullScreenMenuEntry = new MenuEntry(string.Empty);
			_resolutionMenuEntry = new MenuEntry(string.Empty);
			_showFpsMenuEntry = new MenuEntry(string.Empty);
			_showDebugInfoMenuEntry = new MenuEntry(string.Empty);
			SetMenuEntryText();
			var back = new MenuEntry(Strings.Common_Back);

			// Hook up menu event handlers.
			_languageMenuEntry.Selected += LanguageMenuEntrySelected;
			_fullScreenMenuEntry.Selected += FullScreenMenuEntrySelected;
			_resolutionMenuEntry.Selected += ResolutionMenuEntrySelected;
			_showFpsMenuEntry.Selected += ShowFpsMenuEntrySelected;
			_showDebugInfoMenuEntry.Selected += ShowDebugInfoMenuEntrySelected;
			back.Selected += OnCancel;

			// Add entries to the menu.
			MenuEntries.Add(_languageMenuEntry);
			MenuEntries.Add(_fullScreenMenuEntry);
			MenuEntries.Add(_resolutionMenuEntry);
			MenuEntries.Add(_showFpsMenuEntry);
			MenuEntries.Add(_showDebugInfoMenuEntry);
			MenuEntries.Add(back);
		}

		/// <summary>
		/// Saves the settings when leaving the screen, whether by "Back" or by Escape.
		/// </summary>
		protected override void OnCancel(PlayerIndex playerIndex)
		{
			SaveSettings();
			base.OnCancel(playerIndex);
		}

		void SaveSettings()
		{
			var manager = new Settings.SettingsManager();
			var settings = manager.Load<Settings.GeneralSettings>();
			settings.Fullscreen = _fullScreen;
			settings.Width = _resolutions[_currentResolution].X;
			settings.Height = _resolutions[_currentResolution].Y;
			settings.Language = Languages.Available[_currentLanguage].CultureName;
			settings.ShowFps = _showFps;
			settings.ShowDebugInfo = _showDebugInfo;
			manager.Save(settings);
		}

		void LanguageMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			_currentLanguage = (_currentLanguage + 1) % Languages.Available.Count;
			SaveSettings();
			Languages.Apply(Languages.Available[_currentLanguage].CultureName);

			// Every screen reads its text when it is created, so rebuild the menus
			// (keeping the Options screen open) to show them in the new language.
			LoadingScreen.Load(ScreenManager, false, null,
				new BackgroundScreen(), new MainMenuScreen(), new OptionsMenuScreen());
		}

		static int IndexOf(Languages.Language language)
		{
			for (var i = 0; i < Languages.Available.Count; ++i)
				if (Languages.Available[i] == language)
					return i;
			return 0;
		}

		void ResolutionMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			_currentResolution = (_currentResolution + 1) % _resolutions.Count;

			// Picking a window size switches back to windowed mode.
			_fullScreen = false;
			ApplyDisplaySettings();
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

		void FullScreenMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			_fullScreen = !_fullScreen;
			ApplyDisplaySettings();
			SetMenuEntryText();
		}

		void ApplyDisplaySettings()
		{
			var resolution = _resolutions[_currentResolution];
			Static.Game.ApplyDisplaySettings(_fullScreen, resolution.X, resolution.Y);
		}

		void SetMenuEntryText()
		{
			_languageMenuEntry.Text = string.Format(Strings.Options_Language, Languages.Available[_currentLanguage].DisplayName);
			_fullScreenMenuEntry.Text = string.Format(Strings.Options_FullScreen, _fullScreen ? Strings.Common_Yes : Strings.Common_No);
			_resolutionMenuEntry.Text = string.Format(Strings.Options_Resolution, _resolutions[_currentResolution].X, _resolutions[_currentResolution].Y);
			_showFpsMenuEntry.Text = string.Format(Strings.Options_ShowFps, _showFps ? Strings.Common_Yes : Strings.Common_No);
			_showDebugInfoMenuEntry.Text = string.Format(Strings.Options_ShowDebugInfo, _showDebugInfo ? Strings.Common_Yes : Strings.Common_No);
		}
	}
}
