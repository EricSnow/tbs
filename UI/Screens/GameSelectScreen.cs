using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	internal class GameSelectScreen : MenuScreen
	{
		readonly MenuEntry _mapMenuEntry;
		readonly MenuEntry _fogMenuEntry;
		readonly FogOption _fog = new FogOption();

		readonly ILoggerFactory _logging;
		readonly ListChoice _maps;

		public GameSelectScreen(ILoggerFactory logging)
			: base(Strings.Play_Title)
		{
			_logging = logging;
			_maps = new ListChoice(new MapStore(logging.CreateLogger<MapStore>()).GetMapNames());

			// Create our menu entries.
			_mapMenuEntry = new MenuEntry(string.Empty);
			SetMenuEntryText();
			_fogMenuEntry = new MenuEntry(_fog.Line);
			var start = new MenuEntry(Strings.Play_Start);
			var back = new MenuEntry(Strings.Common_Back);

			// Hook up menu event handlers.
			_mapMenuEntry.Selected += MapMenuEntrySelected;
			_fogMenuEntry.Selected += FogMenuEntrySelected;
			start.Selected += StartMenuEntrySelected;
			back.Selected += OnCancel;

			// Add entries to the menu.
			MenuEntries.Add(_mapMenuEntry);
			MenuEntries.Add(_fogMenuEntry);
			MenuEntries.Add(start);
			MenuEntries.Add(back);
		}

		void MapMenuEntrySelected(object sender, PlayerIndexEventArgs e) => StepMap(1);

		/// <summary>Left and Right browse the maps both ways (#169) and switch the fog, as they change values on other menus.</summary>
		protected override void OnChangeEntry(int entryIndex, int step)
		{
			if (MenuEntries[entryIndex] == _mapMenuEntry)
				StepMap(step);
			else if (MenuEntries[entryIndex] == _fogMenuEntry)
				SwitchFog();
		}

		void StepMap(int step)
		{
			_maps.Step(step);
			SetMenuEntryText();
		}

		void FogMenuEntrySelected(object sender, PlayerIndexEventArgs e) => SwitchFog();

		void SwitchFog()
		{
			_fog.Switch();
			_fogMenuEntry.Text = _fog.Line;
		}

		void StartMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			if (_maps.IsEmpty)
				return;

			var players = LoadOrExplain(LoadPlayers, e.PlayerIndex);
			if (players == null)
				return;

			if (TeamChoices.AreOffered(players.Length))
				ScreenManager.AddScreen(new TeamsScreen(players, Start), e.PlayerIndex);
			else
				Start(players.Select(p => p.Team).ToList(), e.PlayerIndex);
		}

		/// <summary>The players of the chosen map, to know how many there are and their colours.</summary>
		private Player[] LoadPlayers() =>
			new MapStore(_logging.CreateLogger<MapStore>()).Load(_maps.Current, GameData.CreateTerrains(), UnitCatalog.Load(),
				(index, version) => new Player(index + 1, version)).Players;

		/// <summary>Starts the game on the chosen map with each player's team.</summary>
		private void Start(IReadOnlyList<Team> teams, PlayerIndex playerIndex)
		{
			var gameplay = LoadOrExplain(() => GameplayScreen.ForMap(_logging, _maps.Current, teams, _fog), playerIndex);
			if (gameplay != null)
				LoadingScreen.Load(ScreenManager, true, playerIndex, gameplay);
		}

		/// <summary>Loads something from the chosen map, or shows why it can't and returns null.</summary>
		private T LoadOrExplain<T>(Func<T> load, PlayerIndex playerIndex) where T : class
		{
			try
			{
				return load();
			}
			catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
			{
				_logging.CreateLogger<GameSelectScreen>().LogWarning(ex, "The map {Map} couldn't be loaded to play", _maps.Current);
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Error_LoadMap, ex.Message)), playerIndex);
				return null;
			}
		}

		void SetMenuEntryText()
		{
			_mapMenuEntry.Text = string.Format(Strings.MapSelect_Map, _maps.Current ?? Strings.MapSelect_None);
			_mapMenuEntry.Choices = _maps.Items.Select(name => string.Format(Strings.MapSelect_Map, name)).ToList();
		}
	}
}
