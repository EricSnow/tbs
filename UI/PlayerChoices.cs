using System.Collections.Generic;
using System.Linq;
using TBS.AI;
using TBS.Core.Localization;
using TBS.Core.Players;

namespace TBS.UI
{
	/// <summary>
	/// Who plays each player in the game about to start (#178), a person or the computer,
	/// and their team (#127), as chosen on the Players screen. Player 1 starts as a person
	/// and the others as the computer, as before there was a choice.
	/// </summary>
	internal sealed class PlayerChoices
	{
		private readonly bool[] _people;

		/// <param name="playerCount">How many players the map has.</param>
		public PlayerChoices(int playerCount)
		{
			_people = new bool[playerCount];
			_people[0] = true;
			Teams = new TeamChoices(playerCount);
		}

		/// <summary>Each player's team.</summary>
		public TeamChoices Teams { get; }

		/// <summary>Whether a person plays each player, in turn order.</summary>
		public IReadOnlyList<bool> People => _people;

		/// <summary>
		/// Whether someone plays: a game with only computers would be over at once, because
		/// it ends when no person is left.
		/// </summary>
		public bool HasPerson => _people.Any(p => p);

		/// <summary>Whether teams can be chosen: with two players, they can only be enemies.</summary>
		public bool TeamsAreOffered => TeamChoices.AreOffered(_people.Length);

		/// <summary>Why the game can't start as chosen, to show the player; null when it can.</summary>
		public string Problem =>
			!HasPerson ? Strings.GamePlayers_NoPerson
			: !Teams.HasTwoSides ? Strings.Teams_OneSide
			: null;

		/// <summary>The menu line for a player: who plays them, and their team when teams are offered.</summary>
		/// <param name="player">The player's zero-based index.</param>
		/// <param name="colour">The name of the player's colour.</param>
		public string Line(int player, string colour)
		{
			var who = _people[player] ? Strings.GamePlayers_Person : Strings.GamePlayers_Computer;
			return TeamsAreOffered
				? string.Format(Strings.GamePlayers_PlayerWithTeam, player + 1, colour, who, DisplayNames.Team(Teams.Teams[player]))
				: string.Format(Strings.GamePlayers_Player, player + 1, colour, who);
		}

		/// <summary>Switches a player between a person and the computer.</summary>
		/// <param name="player">The player's zero-based index.</param>
		public void TogglePerson(int player) => _people[player] = !_people[player];

		/// <summary>Creates a player as chosen, to place on the map.</summary>
		/// <param name="index">The player's zero-based index.</param>
		/// <param name="version">The player's colour, from the map.</param>
		/// <param name="decisions">Where a computer player's decisions come from.</param>
		public Player CreatePlayer(int index, int version, DecisionFactory decisions)
		{
			var player = _people[index]
				? new Player(index + 1, version)
				: new PlayerAI(index + 1, version, 0, decisions);
			player.Team = Teams.Teams[index];
			return player;
		}
	}
}
