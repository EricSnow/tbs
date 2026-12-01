using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TBS.Screens
{
	class MapEditorLoadScreen : MenuScreen
	{
		readonly MenuEntry _mapMenuEntry;

		readonly List<string> _maps;
		int _currentMap;

		public MapEditorLoadScreen()
			: base("Load map")
		{
			_maps = GamePaths.GetMapNames().ToList();

			// Create our menu entries.
			_mapMenuEntry = new MenuEntry(string.Empty);
			SetMenuEntryText();
			var load = new MenuEntry("Load");
			var delete = new MenuEntry("Delete");
			var back = new MenuEntry("Back");

			// Hook up menu event handlers.
			_mapMenuEntry.Selected += MapMenuEntrySelected;
			load.Selected += LoadMenuEntrySelected;
			delete.Selected += DeleteMenuEntrySelected;
			back.Selected += OnCancel;

			// Add entries to the menu.
			MenuEntries.Add(_mapMenuEntry);
			MenuEntries.Add(load);
			MenuEntries.Add(delete);
			MenuEntries.Add(back);
		}

		void MapMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (_maps.Count == 0)
				return;
			_currentMap = (_currentMap + 1) % _maps.Count;
			SetMenuEntryText();
		}

		void LoadMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (_maps.Count == 0)
				return;

			MapEditorScreen editor;
			try
			{
				editor = new MapEditorScreen(_maps[_currentMap]);
			}
			catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
			{
				ScreenManager.AddScreen(new MessageBoxScreen("Could not load the map:\n" + ex.Message), e.PlayerIndex);
				return;
			}

			LoadingScreen.Load(ScreenManager, true, e.PlayerIndex, editor);
		}

		void SetMenuEntryText()
		{
			_mapMenuEntry.Text = "Map: " + (_maps.Count == 0 ? "(none)" : _maps[_currentMap]);
		}

		protected void DeleteMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (_maps.Count == 0)
				return;

			var message = "Are you sure you want to delete \"" + _maps[_currentMap] + "\"?";
			var confirmDeleteMessageBox = new MessageBoxScreen(message);
			confirmDeleteMessageBox.Accepted += ConfirmDeleteMessageBoxAccepted;
			ScreenManager.AddScreen(confirmDeleteMessageBox, e.PlayerIndex);
		}

		void ConfirmDeleteMessageBoxAccepted(object sender, PlayerIndexEventArgs e)
		{
			try
			{
				File.Delete(GamePaths.MapFile(_maps[_currentMap]));
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
				ScreenManager.AddScreen(new MessageBoxScreen("Could not delete the map:\n" + ex.Message), e.PlayerIndex);
				return;
			}

			_maps.RemoveAt(_currentMap);
			_currentMap = _maps.Count == 0 ? 0 : _currentMap % _maps.Count;
			SetMenuEntryText();
		}
	}
}
