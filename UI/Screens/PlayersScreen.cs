using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Players;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// Who plays each player, a person or the computer (#178), and their team when there
	/// are more than two players (#127), before a game starts. Enter switches between a
	/// person and the computer; Left and Right change the team, or switch too when there
	/// are no teams to choose.
	/// </summary>
	internal class PlayersScreen : MenuScreen
	{
		private readonly IReadOnlyList<Player> _players;
		private readonly PlayerChoices _choices;
		private readonly Action<PlayerChoices, PlayerIndex> _start;

		/// <param name="players">The map's players, in turn order.</param>
		/// <param name="start">Starts the game with the choices made.</param>
		public PlayersScreen(IReadOnlyList<Player> players, Action<PlayerChoices, PlayerIndex> start)
			: base(Strings.GamePlayers_Title)
		{
			_players = players;
			_choices = new PlayerChoices(players.Count);
			_start = start;

			for (var i = 0; i < players.Count; ++i)
			{
				var player = i;
				var entry = new MenuEntry(string.Empty);
				entry.Selected += (sender, e) => TogglePerson(player);
				MenuEntries.Add(entry);
			}
			var startEntry = new MenuEntry(Strings.Play_Start);
			startEntry.Selected += StartSelected;
			MenuEntries.Add(startEntry);
			var back = new MenuEntry(Strings.Common_Back);
			back.Selected += OnCancel;
			MenuEntries.Add(back);

			SetMenuEntryText();
		}

		protected override void OnChangeEntry(int entryIndex, int step)
		{
			if (entryIndex >= _players.Count)
				return;
			if (_choices.TeamsAreOffered)
				_choices.Teams.Change(entryIndex, step);
			else
				_choices.TogglePerson(entryIndex);
			SetMenuEntryText();
		}

		private void TogglePerson(int player)
		{
			_choices.TogglePerson(player);
			SetMenuEntryText();
		}

		private void StartSelected(object sender, PlayerIndexEventArgs e)
		{
			var problem = _choices.Problem;
			if (problem == null)
				_start(_choices, e.PlayerIndex);
			else
				ScreenManager.AddScreen(new MessageBoxScreen(problem, false), e.PlayerIndex);
		}

		private void SetMenuEntryText()
		{
			for (var i = 0; i < _players.Count; ++i)
				MenuEntries[i].Text = _choices.Line(i, MapPlayersScreen.ColourName(_players[i].Version));
		}
	}
}
