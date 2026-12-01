using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TBS.Screens
{
	internal class OptionsMenuScreen : MenuScreen
	{
		private readonly MenuEntry _languageMenuEntry;
		private readonly MenuEntry _fullScreenMenuEntry;
		private readonly MenuEntry _resolutionMenuEntry;

		private static readonly string[] Languages = {"English"};
		private static int _currentLanguage;

		private bool _fullScreen;
		private int _currentResolution;
		private readonly List<Point> _resolutions;

		private static readonly Point[] AvailableResolutions =
		{
			new Point(640, 480),
			new Point(800, 480),
			new Point(800, 600),
			new Point(854, 480),
			new Point(1024, 600),
			new Point(1024, 768),
			new Point(1152, 768),
			new Point(1280, 720),
			new Point(1280, 768),
			new Point(1280, 800),
			new Point(1280, 854),
			new Point(1280, 960),
			new Point(1280, 1024),
			new Point(1366, 768),
			new Point(1400, 1050),
			new Point(1440, 900),
			new Point(1440, 960),
			new Point(1600, 1200),
			new Point(1680, 1050),
			new Point(1920, 1080),
			new Point(1920, 1200),
			new Point(2048, 1080),
			new Point(2048, 1536),
			new Point(2560, 1440),
			new Point(2560, 1600),
			new Point(2560, 2048),
			new Point(3840, 2160)
		};

		public OptionsMenuScreen() : base("Options")
		{
			var settings = new Settings.SettingsManager().Load<Settings.GeneralSettings>();
			_fullScreen = settings.Fullscreen;

			// Offer window sizes that fit on the display and share its aspect ratio, plus 800x600.
			var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
			var ratio = (float)display.Width / display.Height;
			_resolutions = AvailableResolutions
				.Where(res => Math.Abs((float)res.X / res.Y - ratio) < 0.001f && res.X <= display.Width && res.Y <= display.Height
					|| res.X == 800 && res.Y == 600)
				.ToList();

			// Start on the saved window size, adding it to the list if needed, so that
			// leaving this screen doesn't silently change the resolution.
			var saved = new Point(settings.Width, settings.Height);
			if (!_resolutions.Contains(saved))
			{
				_resolutions.Add(saved);
				_resolutions.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
			}
			_currentResolution = _resolutions.IndexOf(saved);

			// Create our menu entries.
			_languageMenuEntry = new MenuEntry(string.Empty);
			_fullScreenMenuEntry = new MenuEntry(string.Empty);
			_resolutionMenuEntry = new MenuEntry(string.Empty);
			SetMenuEntryText();
			var back = new MenuEntry("Back");

			// Hook up menu event handlers.
			_languageMenuEntry.Selected += LanguageMenuEntrySelected;
			_fullScreenMenuEntry.Selected += FullScreenMenuEntrySelected;
			_resolutionMenuEntry.Selected += ResolutionMenuEntrySelected;
			back.Selected += OnCancel;

			// Add entries to the menu.
			MenuEntries.Add(_languageMenuEntry);
			MenuEntries.Add(_fullScreenMenuEntry);
			MenuEntries.Add(_resolutionMenuEntry);
			MenuEntries.Add(back);
		}

		/// <summary>
		/// Saves the settings when leaving the screen, whether by "Back" or by Escape.
		/// </summary>
		protected override void OnCancel(PlayerIndex playerIndex)
		{
			var manager = new Settings.SettingsManager();
			var settings = manager.Load<Settings.GeneralSettings>();
			settings.Fullscreen = _fullScreen;
			settings.Width = _resolutions[_currentResolution].X;
			settings.Height = _resolutions[_currentResolution].Y;
			manager.Save(settings);

			base.OnCancel(playerIndex);
		}

		void LanguageMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			_currentLanguage = (_currentLanguage + 1) % Languages.Length;
			SetMenuEntryText();
		}

		void ResolutionMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			_currentResolution = (_currentResolution + 1) % _resolutions.Count;

			// Picking a window size switches back to windowed mode.
			_fullScreen = false;
			ApplyDisplaySettings();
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
			_languageMenuEntry.Text = "Language: " + Languages[_currentLanguage];
			_fullScreenMenuEntry.Text = "Full screen: " + (_fullScreen ? "True" : "False");
			_resolutionMenuEntry.Text = "Resolution: " + _resolutions[_currentResolution].X + "x" + _resolutions[_currentResolution].Y;
		}
	}
}
