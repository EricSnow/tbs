using System;
using System.IO;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	internal class GameSelectScreen : MenuScreen
	{
		readonly MenuEntry _mapMenuEntry;

		readonly string[] _maps;
		int _currentMap;

		public GameSelectScreen()
			: base(Strings.Play_Title)
		{
			_maps = new MapStore().GetMapNames();

			// Create our menu entries.
			_mapMenuEntry = new MenuEntry(string.Empty);
			SetMenuEntryText();
			var start = new MenuEntry(Strings.Play_Start);
			var back = new MenuEntry(Strings.Common_Back);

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
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Error_LoadMap, ex.Message)), e.PlayerIndex);
				return;
			}

			LoadingScreen.Load(ScreenManager, true, e.PlayerIndex, gameplay);
		}

		void SetMenuEntryText()
		{
			_mapMenuEntry.Text = string.Format(Strings.MapSelect_Map, _maps.Length == 0 ? Strings.MapSelect_None : _maps[_currentMap]);
		}
	}
}
