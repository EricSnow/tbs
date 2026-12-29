using System;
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
		readonly ListChoice _maps;

		public MapEditorLoadScreen(ILoggerFactory logging)
			: base(Strings.LoadMap_Title)
		{
			_logging = logging;
			_log = logging.CreateLogger<MapEditorLoadScreen>();
			_store = new MapStore(logging.CreateLogger<MapStore>());
			_maps = new ListChoice(_store.GetMapNames());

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

		void MapMenuEntrySelected(object sender, PlayerIndexEventArgs e) => StepMap(1);

		/// <summary>Left and Right browse the maps both ways (#169), as they change values on other menus.</summary>
		protected override void OnChangeEntry(int entryIndex, int step)
		{
			if (MenuEntries[entryIndex] == _mapMenuEntry)
				StepMap(step);
		}

		void StepMap(int step)
		{
			_maps.Step(step);
			SetMenuEntryText();
		}

		void LoadMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (_maps.IsEmpty)
				return;

			MapEditorScreen editor;
			try
			{
				editor = new MapEditorScreen(_logging, _maps.Current);
			}
			catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
			{
				_log.LogWarning(ex, "The map {Map} couldn't be loaded to edit", _maps.Current);
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Error_LoadMap, ex.Message)), e.PlayerIndex);
				return;
			}

			LoadingScreen.Load(ScreenManager, true, e.PlayerIndex, editor);
		}

		void SetMenuEntryText()
		{
			_mapMenuEntry.Text = string.Format(Strings.MapSelect_Map, _maps.Current ?? Strings.MapSelect_None);
			_mapMenuEntry.Choices = _maps.Items.Select(name => string.Format(Strings.MapSelect_Map, name)).ToList();
		}

		protected void DeleteMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (_maps.IsEmpty)
				return;

			var mapName = _maps.Current;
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
			var mapName = _maps.Current;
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

			_maps.RemoveCurrent();
			SetMenuEntryText();
		}
	}
}
