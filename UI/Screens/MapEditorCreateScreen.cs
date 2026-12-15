using System;
using System.IO;
using Microsoft.Extensions.Logging;
using TBS.Core;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.UI.Input;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	internal class MapEditorCreateScreen : MenuScreen
	{
		private string _mapName = "";
		private int _mapWidth = MapDocument.MinSize, _mapHeight = MapDocument.MinSize;

		private readonly MenuEntry _mapNameMenuEntry;
		private readonly MenuEntry _mapWidthMenuEntry, _mapHeightMenuEntry;

		public MapEditorCreateScreen()
			: base(Strings.CreateMap_Title)
		{
			_mapName = Strings.CreateMap_DefaultName;

			// Create our menu entries.
			_mapNameMenuEntry = new MenuEntry(string.Format(Strings.CreateMap_Name, _mapName));
			_mapWidthMenuEntry = new MenuEntry(string.Format(Strings.CreateMap_Width, _mapWidth));
			_mapHeightMenuEntry = new MenuEntry(string.Format(Strings.CreateMap_Height, _mapHeight));
			var create = new MenuEntry(Strings.CreateMap_Create);
			var back = new MenuEntry(Strings.Common_Back);

			// Hook up menu event handlers.
			_mapNameMenuEntry.Focus += MapNameMenuEntryFocus;
			_mapNameMenuEntry.Unfocus += MapNameMenuEntryUnfocus;
			_mapWidthMenuEntry.Selected += MapWidthMenuEntrySelected;
			_mapHeightMenuEntry.Selected += MapHeightMenuEntrySelected;
			create.Selected += CreateMenuEntrySelected;
			back.Selected += OnCancel;

			// Add entries to the menu.
			AddMenuEntry(_mapNameMenuEntry);
			AddMenuEntry(_mapWidthMenuEntry);
			AddMenuEntry(_mapHeightMenuEntry);
			AddMenuEntry(create);
			AddMenuEntry(back);
		}

		void MapWidthMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			KeyboardTracker.Get().GetText = false;
			_mapWidth = NextSize(_mapWidth, MapDocument.MaxWidth);
			SetMenuEntryText();
		}
		/// <summary>The next size when cycling through sizes, wrapping back to the smallest.</summary>
		static int NextSize(int size, int max) => size >= max ? MapDocument.MinSize : size + 1;

		void MapHeightMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			KeyboardTracker.Get().GetText = false;
			_mapHeight = NextSize(_mapHeight, MapDocument.MaxHeight);
			SetMenuEntryText();
		}
		void MapNameMenuEntryFocus(object sender, PlayerIndexEventArgs e)
		{
			KeyboardTracker.Get().GetText = true;
			KeyboardTracker.Get().Text = _mapName;
			KeyboardTracker.Get().TextEntered = SetMenuEntryText;
			SetMenuEntryText();
		}

		static void MapNameMenuEntryUnfocus(object sender, PlayerIndexEventArgs e)
		{
			KeyboardTracker.Get().GetText = false;
		}

		void SetMenuEntryText(object sender = null, PlayerIndexEventArgs e = null)
		{
			if (KeyboardTracker.Get().GetText)
				_mapName = KeyboardTracker.Get().Text;
			_mapNameMenuEntry.Text = string.Format(Strings.CreateMap_Name, _mapName);
			_mapWidthMenuEntry.Text = string.Format(Strings.CreateMap_Width, _mapWidth);
			_mapHeightMenuEntry.Text = string.Format(Strings.CreateMap_Height, _mapHeight);
		}

		void CreateMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (!GamePaths.IsValidMapName(_mapName))
			{
				ScreenManager.AddScreen(new MessageBoxScreen(Strings.CreateMap_InvalidName), e.PlayerIndex);
				return;
			}
			var maps = new MapStore(Logging.CreateLogger<MapStore>());
			if (maps.Exists(_mapName))
			{
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.CreateMap_AlreadyExists, _mapName)), e.PlayerIndex);
				return;
			}

			MapEditorScreen editor;
			try
			{
				maps.Create(_mapName, _mapWidth, _mapHeight);
				editor = new MapEditorScreen(Logging, _mapName);
			}
			catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
			{
				Logging.CreateLogger<MapEditorCreateScreen>().LogWarning(ex, "The map {Map} couldn't be created", _mapName);
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Error_CreateMap, ex.Message)), e.PlayerIndex);
				return;
			}

			KeyboardTracker.Get().GetText = false;
			LoadingScreen.Load(ScreenManager, true, e.PlayerIndex, editor);
		}
	}
}
