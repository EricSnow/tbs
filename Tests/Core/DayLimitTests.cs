using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;

namespace TBS.Tests.Core
{
	/// <summary>A day limit ends the game after the last turn of that day; the most buildings wins (#234).</summary>
	[TestClass]
	public class DayLimitTests
	{
		/// <summary>A game between people, each with a unit and the given number of cities.</summary>
		private static GameSession GameWith(int? dayLimit, params int[] cities) => GameWith(dayLimit, new Team[cities.Length], cities);

		private static GameSession GameWith(int? dayLimit, Team[] teams, int[] cities)
		{
			var players = new Player[cities.Length];
			for (var i = 0; i < players.Length; ++i)
				players[i] = new Player(i + 1, i + 1) { Team = teams[i] };
			return Build(new Board(9, 9, players), dayLimit, cities);
		}

		private static GameSession Build(Board board, int? dayLimit, int[] cities)
		{
			for (var i = 0; i < cities.Length; ++i)
			{
				board.AddUnit("Infantry", board.Players[i], i, 8);
				for (var c = 0; c < cities[i]; ++c)
					board.AddBuilding(BuildingType.City, board.Players[i], i, c);
			}
			return new GameSession(board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog) { Rules = new MatchRules(dayLimit) };
		}

		private static void EndTurns(GameSession session, int count)
		{
			for (var i = 0; i < count; ++i)
				session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);
		}

		[TestMethod]
		public void NoRules_ByDefault()
		{
			var session = new Board(9, 9, new Player(1, 1), new Player(2, 2)).Session();

			Assert.AreSame(MatchRules.None, session.Rules);
			Assert.IsNull(session.Rules.DayLimit);
			Assert.IsNull(session.Rules.CaptureLimit);
		}

		[TestMethod]
		public void WithoutADayLimit_TheGameGoesOn()
		{
			var session = GameWith(null, 2, 1);

			EndTurns(session, 60);

			Assert.IsFalse(session.IsGameOver);
			Assert.AreEqual(31, session.Turn);
		}

		[TestMethod]
		public void TheGameGoesOn_UntilTheLastPlayerOfTheLimitDayEndsTheirTurn()
		{
			var session = GameWith(2, 2, 1);

			EndTurns(session, 3);

			Assert.IsFalse(session.IsGameOver);
			Assert.AreEqual(2, session.Turn);
			Assert.AreEqual(2, session.CurrentPlayerNumber);

			EndTurns(session, 1);

			Assert.IsTrue(session.IsGameOver);
			Assert.AreEqual(2, session.Turn, "the game ends on the limit day, not the next");
			Assert.IsFalse(session.CanSave);
		}

		[TestMethod]
		public void TheMostBuildingsWins()
		{
			var session = GameWith(1, 1, 3, 2);

			EndTurns(session, 3);

			Assert.IsTrue(session.IsGameOver);
			Assert.AreEqual("Day limit reached: Player 2 wins, with the most buildings (3).", session.GameOverMessage);
		}

		[TestMethod]
		public void ATieBetweenTheLeaders_IsADraw()
		{
			var session = GameWith(1, 2, 1, 2);

			EndTurns(session, 3);

			Assert.IsTrue(session.IsGameOver);
			Assert.AreEqual("Day limit reached: a draw, the leaders are tied on buildings (2).", session.GameOverMessage);
		}

		[TestMethod]
		public void ATieBehindTheLeader_IsNoDraw()
		{
			var session = GameWith(1, 3, 1, 1);

			EndTurns(session, 3);

			Assert.AreEqual("Day limit reached: Player 1 wins, with the most buildings (3).", session.GameOverMessage);
		}

		[TestMethod]
		public void ATeamsBuildingsAddUp()
		{
			// The Eagles have 2 + 2, more than player 2's 3 on their own.
			var session = GameWith(1, new[] { Team.Eagles, Team.None, Team.Eagles }, new[] { 2, 3, 2 });

			EndTurns(session, 3);

			Assert.AreEqual("Day limit reached: the Eagles win, with the most buildings (4).", session.GameOverMessage);
		}

		[TestMethod]
		public void APlayerOnTheirOwn_CanBeatATeam()
		{
			var session = GameWith(1, new[] { Team.Cobras, Team.None, Team.Cobras }, new[] { 1, 3, 1 });

			EndTurns(session, 3);

			Assert.AreEqual("Day limit reached: Player 2 wins, with the most buildings (3).", session.GameOverMessage);
		}

		[TestMethod]
		public void DefeatedPlayers_AreLeftOut_AndTheLastPlayerStillInPlaysTheLastTurn()
		{
			// Player 3 has no unit and no factory: out of the game, with nothing left.
			var board = new Board(9, 9, new Player(1, 1), new Player(2, 2), new Player(3, 3));
			var session = Build(board, 1, new[] { 1, 2 });
			Assert.IsFalse(session.CheckForGameOver());
			Assert.IsTrue(board.Players[2].Defeated);

			EndTurns(session, 1);
			Assert.IsFalse(session.IsGameOver);
			EndTurns(session, 1);

			Assert.IsTrue(session.IsGameOver);
			Assert.AreEqual("Day limit reached: Player 2 wins, with the most buildings (2).", session.GameOverMessage);
		}

		[TestMethod]
		public void AnAIsTurn_CanBeTheLastOne()
		{
			var board = new Board(9, 9, new Player(1, 1), new PlayerAI(2, 2));
			var session = Build(board, 1, new[] { 2, 1 });

			EndTurns(session, 1);
			session.FinishAITurns();

			Assert.IsTrue(session.IsGameOver);
			Assert.AreEqual(1, session.Turn);
			Assert.AreEqual("Day limit reached: Player 1 wins, with the most buildings (2).", session.GameOverMessage);
		}

		[TestMethod]
		public void AfterTheDayLimit_EndingATurnDoesNothing()
		{
			var session = GameWith(1, 1, 2);
			EndTurns(session, 2);
			var message = session.GameOverMessage;

			EndTurns(session, 1);

			Assert.AreEqual(message, session.GameOverMessage);
			Assert.AreEqual(1, session.Turn);
			Assert.AreEqual(2, session.CurrentPlayerNumber);
		}
	}
}
