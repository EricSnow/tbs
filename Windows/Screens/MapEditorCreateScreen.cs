using System;
using System.IO;
using TBS.Localization;

namespace TBS.Screens
{
	class MapEditorCreateScreen : MenuScreen
	{
		private string _mapName = "";
		private int _mapWidth = 5, _mapHeight = 5;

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
			Clavier.Get().GetText = false;
			_mapWidth = (_mapWidth - 5 + 1) % 26 + 5;
			SetMenuEntryText();
		}
		void MapHeightMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			Clavier.Get().GetText = false;
			_mapHeight = (_mapHeight - 5 + 1) % 16 + 5;
			SetMenuEntryText();
		}
		void MapNameMenuEntryFocus(object sender, PlayerIndexEventArgs e)
		{
			Clavier.Get().GetText = true;
			Clavier.Get().Text = _mapName;
			Clavier.Get().TextEntered = SetMenuEntryText;
			SetMenuEntryText();
		}

		static void MapNameMenuEntryUnfocus(object sender, PlayerIndexEventArgs e)
		{
			Clavier.Get().GetText = false;
		}

		void SetMenuEntryText(object sender = null, PlayerIndexEventArgs e = null)
		{
			if (Clavier.Get().GetText)
				_mapName = Clavier.Get().Text;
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
			var file = GamePaths.MapFile(_mapName);
			if (File.Exists(file))
			{
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.CreateMap_AlreadyExists, _mapName)), e.PlayerIndex);
				return;
			}

			var txt = "# General information\n\n" +
			          _mapName + "\n" +
			          _mapWidth + "\n" +
			          _mapHeight + "\n" +
			          "1\n" +
			          "2\n" +
			          "0\n" +
			          "0\n\n\n" +
			          "# Terrain\n";
			var line = "\n" + new String('0', _mapWidth);
			for (var i = 0; i < _mapHeight; ++i)
				txt += line;

			MapEditorScreen editor;
			try
			{
				Directory.CreateDirectory(GamePaths.MapsDirectory);
				File.WriteAllText(file, txt);
				editor = new MapEditorScreen(_mapName);
			}
			catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
			{
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Error_CreateMap, ex.Message)), e.PlayerIndex);
				return;
			}

			Clavier.Get().GetText = false;
			LoadingScreen.Load(ScreenManager, true, e.PlayerIndex, editor);
		}
	}
}
