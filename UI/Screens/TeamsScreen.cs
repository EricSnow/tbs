using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Players;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// Each player's team, before a game with more than two players starts (#127).
	/// Enter or Right moves to the next team, Left to the previous one.
	/// </summary>
	internal class TeamsScreen : MenuScreen
	{
		private readonly IReadOnlyList<Player> _players;
		private readonly TeamChoices _choices;
		private readonly Action<IReadOnlyList<Team>, PlayerIndex> _start;

		/// <param name="players">The map's players, in turn order.</param>
		/// <param name="start">Starts the game with each player's team.</param>
		public TeamsScreen(IReadOnlyList<Player> players, Action<IReadOnlyList<Team>, PlayerIndex> start)
			: base(Strings.Teams_Title)
		{
			_players = players;
			_choices = new TeamChoices(players.Count);
			_start = start;

			for (var i = 0; i < players.Count; ++i)
			{
				var player = i;
				var entry = new MenuEntry(string.Empty);
				entry.Selected += (sender, e) => ChangeTeam(player, 1);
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
			if (entryIndex < _players.Count)
				ChangeTeam(entryIndex, step);
		}

		private void ChangeTeam(int player, int step)
		{
			_choices.Change(player, step);
			SetMenuEntryText();
		}

		private void StartSelected(object sender, PlayerIndexEventArgs e)
		{
			if (_choices.HasTwoSides)
				_start(_choices.Teams, e.PlayerIndex);
			else
				ScreenManager.AddScreen(new MessageBoxScreen(Strings.Teams_OneSide, false), e.PlayerIndex);
		}

		private void SetMenuEntryText()
		{
			for (var i = 0; i < _players.Count; ++i)
				MenuEntries[i].Text = string.Format(Strings.Teams_Player, i + 1,
					MapPlayersScreen.ColourName(_players[i].Version), DisplayNames.Team(_choices.Teams[i]));
		}
	}
}
