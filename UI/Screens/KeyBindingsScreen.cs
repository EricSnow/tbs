using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Settings;
using TBS.UI.Input;
using TBS.UI.Layout;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// The keyboard shortcuts (#194): one entry per command with its key. Choosing one waits
	/// for its new key (Escape cancels); a key another command uses is refused. The keys are
	/// used at once and saved when leaving the screen.
	/// </summary>
	internal class KeyBindingsScreen : MenuScreen
	{
		private readonly TbsGame _game;
		private readonly KeyBindings _bindings;
		private readonly List<MenuEntry> _commandEntries = new List<MenuEntry>();

		// The command waiting for its new key, and what waits for it; null when none.
		private KeyCapture _capture;
		private KeyCommand _choosing;

		/// <param name="game">The game, whose key bindings this screen changes.</param>
		public KeyBindingsScreen(TbsGame game) : base(Strings.KeyBindings_Title)
		{
			_game = game;
			_bindings = game.KeyBindings;

			foreach (var command in KeyBindings.Commands)
			{
				var entry = new MenuEntry(string.Empty);
				entry.Selected += (sender, e) => StartChoosing(command, entry);
				_commandEntries.Add(entry);
				AddMenuEntry(entry);
			}
			var restore = new MenuEntry(Strings.KeyBindings_RestoreDefaults);
			var back = new MenuEntry(Strings.Common_Back);
			restore.Selected += (sender, e) =>
			{
				_bindings.RestoreDefaults();
				SetMenuEntryText();
			};
			back.Selected += OnCancel;
			AddMenuEntry(restore);
			AddMenuEntry(back);
			SetMenuEntryText();
		}

		/// <summary>Draws the entries smaller when the window is too low for all of them.</summary>
		protected override void UpdateMenuEntryLocations()
		{
			var scale = MenuFit.Scale(MenuEntries.Count, ScreenManager.Font.LineSpacing, FirstEntryY, ScreenManager.GraphicsDevice.Viewport.Height);
			foreach (var entry in MenuEntries)
				entry.Scale = scale;
			base.UpdateMenuEntryLocations();
		}

		/// <summary>While a command waits for its new key, every key goes to it, and the menu doesn't move.</summary>
		public override void HandleInput(InputState input)
		{
			if (_capture == null)
			{
				base.HandleInput(input);
				return;
			}

			var result = _capture.Update(KeyboardTracker.Get(), out var binding);
			if (result == KeyCaptureResult.Waiting)
				return;
			_capture = null;
			if (result == KeyCaptureResult.Chosen && !_bindings.TryChange(_choosing, binding, out var usedBy))
				ScreenManager.AddScreen(new MessageBoxScreen(KeyBindingLabels.AlreadyUsed(binding, usedBy), false), ControllingPlayer);
			SetMenuEntryText();
		}

		private void StartChoosing(KeyCommand command, MenuEntry entry)
		{
			_choosing = command;
			_capture = new KeyCapture();
			entry.Text = KeyBindingLabels.Waiting(command);
		}

		/// <summary>Saves the keys when leaving the screen, whether by "Back" or by Escape.</summary>
		protected override void OnCancel(PlayerIndex playerIndex)
		{
			var manager = new SettingsManager(_game.Logging.CreateLogger<SettingsManager>());
			var settings = manager.Load<GeneralSettings>();
			settings.KeyBindings = _bindings.ToSettings();
			if (!manager.TrySave(settings, out var error))
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Settings_SaveFailed, error), false), playerIndex);
			base.OnCancel(playerIndex);
		}

		private void SetMenuEntryText()
		{
			for (var i = 0; i < _commandEntries.Count; ++i)
			{
				var command = KeyBindings.Commands[i];
				_commandEntries[i].Text = KeyBindingLabels.Entry(command, _bindings[command]);
			}
		}
	}
}
