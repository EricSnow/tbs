using System;
using System.Collections.Generic;
using System.Linq;
using TBS.Core.Players;

namespace TBS.UI
{
	/// <summary>
	/// The team each player is on in the game about to start (#127), as chosen on the
	/// Players screen. Everyone starts on no team, against everyone else.
	/// </summary>
	internal sealed class TeamChoices
	{
		private static readonly int LastTeam = Enum.GetValues<Team>().Length - 1;

		private readonly Team[] _teams;

		/// <param name="playerCount">How many players the map has.</param>
		public TeamChoices(int playerCount)
		{
			_teams = new Team[playerCount];
		}

		/// <summary>Whether there is anything to choose: with two players, they can only be enemies.</summary>
		public static bool AreOffered(int playerCount) => playerCount > 2;

		/// <summary>Each player's team, in turn order.</summary>
		public IReadOnlyList<Team> Teams => _teams;

		/// <summary>Whether someone has an enemy: the game would be over at once if everyone were on one team.</summary>
		public bool HasTwoSides => _teams[0] == Team.None || _teams.Any(t => t != _teams[0]);

		/// <summary>Moves a player to the next team (step 1) or the previous one (step -1), going round past the last.</summary>
		/// <param name="player">The player's zero-based index.</param>
		/// <param name="step">How many teams to move by.</param>
		public void Change(int player, int step) =>
			_teams[player] = (Team)Cycle.Step((int)_teams[player], step, (int)Team.None, LastTeam);
	}
}
