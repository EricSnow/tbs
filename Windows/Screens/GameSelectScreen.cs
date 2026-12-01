using System;
using System.IO;

namespace TBS.Screens
{
	class GameSelectScreen : MenuScreen
	{
		readonly MenuEntry _mapMenuEntry;

		readonly string[] _maps;
		int _currentMap;

		public GameSelectScreen()
			: base("Play")
		{
			_maps = GamePaths.GetMapNames();

			// Create our menu entries.
			_mapMenuEntry = new MenuEntry(string.Empty);
			SetMenuEntryText();
			var start = new MenuEntry("Start");
			var back = new MenuEntry("Back");

			// Hook up menu event handlers.
			_mapMenuEntry.Selected += MapMenuEntrySelected;
			start.Selected += StartMenuEntrySelected;
			back.Selected += OnCancel;

			// Add entries to the menu.
			MenuEntries.Add(_mapMenuEntry);
			MenuEntries.Add(start);
			MenuEntries.Add(back);
		}

		void MapMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (_maps.Length == 0)
				return;
			_currentMap = (_currentMap + 1) % _maps.Length;
			SetMenuEntryText();
		}

		void StartMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (_maps.Length == 0)
				return;

			GameplayScreen gameplay;
			try
			{
				gameplay = new GameplayScreen(_maps[_currentMap]);
			}
			catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
			{
				ScreenManager.AddScreen(new MessageBoxScreen("Could not load the map:\n" + ex.Message), e.PlayerIndex);
				return;
			}

			LoadingScreen.Load(ScreenManager, true, e.PlayerIndex, gameplay);
		}

		void SetMenuEntryText()
		{
			_mapMenuEntry.Text = "Map: " + (_maps.Length == 0 ? "(none)" : _maps[_currentMap]);
		}
	}
}
