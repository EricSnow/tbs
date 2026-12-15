using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	internal class MapEditorLoadScreen : MenuScreen
	{
		readonly MenuEntry _mapMenuEntry;

		readonly ILoggerFactory _logging;
		readonly ILogger<MapEditorLoadScreen> _log;
		readonly MapStore _store;
		readonly List<string> _maps;
		int _currentMap;

		public MapEditorLoadScreen(ILoggerFactory logging)
			: base(Strings.LoadMap_Title)
		{
			_logging = logging;
			_log = logging.CreateLogger<MapEditorLoadScreen>();
			_store = new MapStore(logging.CreateLogger<MapStore>());
			_maps = _store.GetMapNames().ToList();

			// Create our menu entries.
			_mapMenuEntry = new MenuEntry(string.Empty);
			SetMenuEntryText();
			var load = new MenuEntry(Strings.LoadMap_Load);
			var delete = new MenuEntry(Strings.LoadMap_Delete);
			var back = new MenuEntry(Strings.Common_Back);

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
				editor = new MapEditorScreen(_logging, _maps[_currentMap]);
			}
			catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
			{
				_log.LogWarning(ex, "The map {Map} couldn't be loaded to edit", _maps[_currentMap]);
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Error_LoadMap, ex.Message)), e.PlayerIndex);
				return;
			}

			LoadingScreen.Load(ScreenManager, true, e.PlayerIndex, editor);
		}

		void SetMenuEntryText()
		{
			_mapMenuEntry.Text = string.Format(Strings.MapSelect_Map, _maps.Count == 0 ? Strings.MapSelect_None : _maps[_currentMap]);
		}

		protected void DeleteMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (_maps.Count == 0)
				return;

			var mapName = _maps[_currentMap];
			if (!_store.IsUserMap(mapName))
			{
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.LoadMap_CannotDeleteBundled, mapName), false), e.PlayerIndex);
				return;
			}

			// Deleting the user's copy of a bundled map brings the original back, so say so.
			var question = _store.IsBundledMap(mapName) ? Strings.LoadMap_ConfirmDeleteCopy : Strings.LoadMap_ConfirmDelete;
			var message = string.Format(question, mapName);
			var confirmDeleteMessageBox = new MessageBoxScreen(message);
			confirmDeleteMessageBox.Accepted += ConfirmDeleteMessageBoxAccepted;
			ScreenManager.AddScreen(confirmDeleteMessageBox, e.PlayerIndex);
		}

		void ConfirmDeleteMessageBoxAccepted(object sender, PlayerIndexEventArgs e)
		{
			var mapName = _maps[_currentMap];
			try
			{
				_store.Delete(mapName);
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
				_log.LogWarning(ex, "The map {Map} couldn't be deleted", mapName);
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Error_DeleteMap, ex.Message)), e.PlayerIndex);
				return;
			}

			// A deleted copy of a bundled map leaves the bundled map in the list.
			if (_store.Exists(mapName))
				return;

			_maps.RemoveAt(_currentMap);
			_currentMap = _maps.Count == 0 ? 0 : _currentMap % _maps.Count;
			SetMenuEntryText();
		}
	}
}
