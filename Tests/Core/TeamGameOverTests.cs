using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;

namespace TBS.Tests.Core
{
	/// <summary>The last team standing wins together (#127). Player 1 is human, the others are AIs.</summary>
	[TestClass]
	public class TeamGameOverTests
	{
		private static Board BoardWith(params Team[] teams)
		{
			var players = new Player[teams.Length];
			for (var i = 0; i < teams.Length; ++i)
				players[i] = i == 0 ? new Player(1, 1) { Team = teams[0] } : new PlayerAI(i + 1, i + 1) { Team = teams[i] };
			return new Board(9, 9, players);
		}

		/// <summary>A game where only the given players (by number) still have a unit, and so are still in it.</summary>
		private static GameSession GameWith(Board board, params int[] survivors)
		{
			foreach (var number in survivors)
				board.AddUnit("Infantry", board.Players[number - 1], number, number);
			return board.Session();
		}

		private static void AssertOver(GameSession session, string message)
		{
			Assert.IsTrue(session.CheckForGameOver());
			StringAssert.StartsWith(session.GameOverMessage, message);
		}

		[TestMethod]
		public void TwoAgainstTwo_GoesOnWhileBothTeamsHaveAPlayer()
		{
			var board = BoardWith(Team.Eagles, Team.Cobras, Team.Eagles, Team.Cobras);

			Assert.IsFalse(GameWith(board, 1, 4).CheckForGameOver());
			Assert.IsTrue(board.Players[1].Defeated);
			Assert.IsTrue(board.Players[2].Defeated);
		}

		[TestMethod]
		public void TwoAgainstTwo_BothEnemiesOut_TheTeamWins()
		{
			var session = GameWith(BoardWith(Team.Eagles, Team.Cobras, Team.Eagles, Team.Cobras), 1, 3);

			AssertOver(session, "The Eagles win on day 1!\nPlayer 2 has no units");
		}

		[TestMethod]
		public void AFallenAlly_StillWinsWithTheTeam()
		{
			AssertOver(GameWith(BoardWith(Team.Wolves, Team.Wolves, Team.None), 1), "The Wolves win on day 1!");
		}

		[TestMethod]
		public void OneAgainstTwo_ThePlayerOnTheirOwnWins()
		{
			AssertOver(GameWith(BoardWith(Team.None, Team.Bears, Team.Bears), 1), "Player 1 wins on day 1!");
		}

		[TestMethod]
		public void OneAgainstTwo_TheTeamWins()
		{
			AssertOver(GameWith(BoardWith(Team.None, Team.Bears, Team.Bears), 2, 3), "The Bears win on day 1!");
		}

		[TestMethod]
		public void WithoutTeams_TwoPlayersLeft_GoOn()
		{
			Assert.IsFalse(GameWith(BoardWith(Team.None, Team.None, Team.None), 1, 2).CheckForGameOver());
		}

		[TestMethod]
		public void TheHumanIsOut_WhileAnAllyFightsOn_Defeat()
		{
			AssertOver(GameWith(BoardWith(Team.Eagles, Team.Eagles, Team.Cobras), 2, 3), "You were defeated on day 1.");
		}

		[TestMethod]
		public void AFallenAlly_LeavesTheMap_AndItsBuildingsTurnNeutral()
		{
			var board = BoardWith(Team.Eagles, Team.Eagles, Team.Cobras);
			var hq = board.AddBuilding(BuildingType.Headquarter, board.Players[1], 8, 0);
			var city = board.AddBuilding(BuildingType.City, board.Players[1], 8, 1);
			var session = GameWith(board, 1, 2, 3);
			var capturer = board.AddUnit("Infantry", board.Players[2], 8, 0);

			capturer.Capture(hq);
			capturer.Capture(hq);

			Assert.IsFalse(session.CheckForGameOver());
			Assert.IsFalse(session.Units.Any(u => u.Player == board.Players[1]));
			Assert.IsNull(city.Player);
		}
	}
}
