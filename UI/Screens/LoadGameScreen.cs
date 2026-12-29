using System;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using TBS.Core.Localization;
using TBS.Core.Saves;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// Chooses a saved game to play on, or to delete (#95). The latest one is shown first,
	/// so continuing the last game takes the fewest clicks.
	/// </summary>
	internal class LoadGameScreen : MenuScreen
	{
		private readonly ILoggerFactory _logging;
		private readonly ILogger<LoadGameScreen> _log;
		private readonly SaveStore _store;
		private readonly ListChoice _games;
		private readonly MenuEntry _gameEntry;

		public LoadGameScreen(ILoggerFactory logging)
			: base(Strings.LoadGame_Title)
		{
			_logging = logging;
			_log = logging.CreateLogger<LoadGameScreen>();
			_store = new SaveStore(logging.CreateLogger<SaveStore>());
			_games = new ListChoice(_store.GetNames());

			_gameEntry = new MenuEntry(string.Empty);
			var load = new MenuEntry(Strings.LoadMap_Load);
			var delete = new MenuEntry(Strings.LoadMap_Delete);
			var back = new MenuEntry(Strings.Common_Back);

			_gameEntry.Selected += (sender, e) => StepGame(1);
			load.Selected += LoadEntrySelected;
			delete.Selected += DeleteEntrySelected;
			back.Selected += OnCancel;

			AddMenuEntry(_gameEntry);
			AddMenuEntry(load);
			AddMenuEntry(delete);
			AddMenuEntry(back);
			SetMenuEntryText();
		}

		/// <summary>Left and Right browse the saved games both ways (#169), as they change values on other menus.</summary>
		protected override void OnChangeEntry(int entryIndex, int step)
		{
			if (MenuEntries[entryIndex] == _gameEntry)
				StepGame(step);
		}

		private void StepGame(int step)
		{
			_games.Step(step);
			SetMenuEntryText();
		}

		private void LoadEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (_games.IsEmpty)
				return;

			var name = _games.Current;
			GameplayScreen gameplay;
			try
			{
				gameplay = GameplayScreen.ForSavedGame(_logging, _store, name);
			}
			catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
			{
				_log.LogWarning(ex, "The saved game {Name} couldn't be loaded", name);
				// What is wrong with a file is already a whole sentence.
				var message = ex is InvalidDataException ? ex.Message : string.Format(Strings.Error_LoadGame, ex.Message);
				ScreenManager.AddScreen(new MessageBoxScreen(message, false), e.PlayerIndex);
				return;
			}

			LoadingScreen.Load(ScreenManager, true, e.PlayerIndex, gameplay);
		}

		private void DeleteEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (_games.IsEmpty)
				return;

			var confirm = new MessageBoxScreen(string.Format(Strings.LoadGame_ConfirmDelete, _store.DisplayName(_games.Current)));
			confirm.Accepted += DeleteConfirmed;
			ScreenManager.AddScreen(confirm, e.PlayerIndex);
		}

		private void DeleteConfirmed(object sender, PlayerIndexEventArgs e)
		{
			var name = _games.Current;
			try
			{
				_store.Delete(name);
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
				_log.LogWarning(ex, "The saved game {Name} couldn't be deleted", name);
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Error_DeleteGame, ex.Message), false), e.PlayerIndex);
				return;
			}

			_games.RemoveCurrent();
			SetMenuEntryText();
		}

		private void SetMenuEntryText()
		{
			_gameEntry.Text = string.Format(Strings.LoadGame_Game, _games.Current == null ? Strings.LoadGame_None : _store.DisplayName(_games.Current));
			_gameEntry.Choices = _games.Items.Select(name => string.Format(Strings.LoadGame_Game, _store.DisplayName(name))).ToList();
		}
	}
}
