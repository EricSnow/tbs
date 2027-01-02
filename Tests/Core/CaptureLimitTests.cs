using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;

namespace TBS.Tests.Core
{
	/// <summary>A capture limit ends the game as soon as a side owns that many buildings (#235).</summary>
	[TestClass]
	public class CaptureLimitTests
	{
		/// <summary>Where player 1's infantry stands, next to <see cref="Target"/>.</summary>
		private static readonly Point Capturer = new Point(8, 0);
		private static readonly Point Target = new Point(8, 1);

		/// <summary>
		/// A game between people on the given teams, each with an infantry and the given number of
		/// cities; player 1's infantry stands next to an empty tile where a test puts a building.
		/// </summary>
		private static GameSession GameWith(int? captureLimit, Team[] teams, int[] cities, out Board board)
		{
			var players = new Player[cities.Length];
			for (var i = 0; i < players.Length; ++i)
				players[i] = new Player(i + 1, i + 1) { Team = teams[i] };
			board = new Board(9, 9, players);
			board.AddUnit("Infantry", players[0], Capturer.X, Capturer.Y);
			for (var i = 0; i < cities.Length; ++i)
			{
				if (i > 0)
					board.AddUnit("Infantry", players[i], i, 8);
				for (var c = 0; c < cities[i]; ++c)
					board.AddBuilding(BuildingType.City, players[i], i, c);
			}
			return new GameSession(board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog) { Rules = new MatchRules(CaptureLimit: captureLimit) };
		}

		private static GameSession GameWith(int? captureLimit, params int[] cities) =>
			GameWith(captureLimit, new Team[cities.Length], cities, out _);

		/// <summary>Player 1's infantry captures the building on <see cref="Target"/>, then the game checks whether it is over.</summary>
		private static bool CaptureAndCheck(GameSession session)
		{
			session.Select(session.UnitAt(Capturer));
			session.Execute(GameSession.ContextCapture, GameSession.ActionCapture, Target);
			return session.CheckForGameOver();
		}

		[TestMethod]
		public void WithoutACaptureLimit_OwningManyBuildingsWinsNothing()
		{
			var session = GameWith(null, 8, 1);

			Assert.IsFalse(session.CheckForGameOver());
		}

		[TestMethod]
		public void BelowTheLimit_TheGameGoesOn()
		{
			var session = GameWith(3, 2, 2);

			Assert.IsFalse(session.CheckForGameOver());
		}

		[TestMethod]
		public void CapturingTheLastBuildingNeeded_WinsAtOnce()
		{
			var session = GameWith(3, new Team[2], new[] { 2, 1 }, out var board);
			var city = board.AddBuilding(BuildingType.City, null, Target.X, Target.Y);

			Assert.IsTrue(CaptureAndCheck(session));

			Assert.AreSame(board.Players[0], city.Player);
			Assert.IsTrue(session.IsGameOver);
			Assert.AreEqual("Capture limit reached: Player 1 wins, with 3 buildings.", session.GameOverMessage);
			Assert.IsFalse(session.CanSave);
		}

		[TestMethod]
		public void ANeutralizedBuilding_CountsForNoOne()
		{
			var session = GameWith(3, new Team[2], new[] { 2, 1 }, out var board);
			var city = board.AddBuilding(BuildingType.City, board.Players[1], Target.X, Target.Y);

			Assert.IsFalse(CaptureAndCheck(session));

			Assert.IsTrue(city.Neutralized, "player 2 lost it, and player 1 doesn't own it yet");
			Assert.AreEqual(2, board.Players[0].Buildings.Count);
			Assert.IsFalse(session.IsGameOver);
		}

		[TestMethod]
		public void ATeamsBuildingsAddUp()
		{
			// The Eagles have 1 + 1, and player 1 captures a third; player 2 on their own has 2.
			var session = GameWith(3, new[] { Team.Eagles, Team.None, Team.Eagles }, new[] { 1, 2, 1 }, out var board);
			board.AddBuilding(BuildingType.City, null, Target.X, Target.Y);

			Assert.IsTrue(CaptureAndCheck(session));

			Assert.AreEqual("Capture limit reached: the Eagles win, with 3 buildings.", session.GameOverMessage);
		}

		[TestMethod]
		public void APlayerOnTheirOwn_CanReachItBeforeATeam()
		{
			var session = GameWith(3, new[] { Team.None, Team.Cobras, Team.Cobras }, new[] { 2, 1, 1 }, out var board);
			board.AddBuilding(BuildingType.City, null, Target.X, Target.Y);

			Assert.IsTrue(CaptureAndCheck(session));

			Assert.AreEqual("Capture limit reached: Player 1 wins, with 3 buildings.", session.GameOverMessage);
		}

		[TestMethod]
		public void DefeatedPlayers_AreLeftOut_AndSaidWhy()
		{
			// Player 3 has no unit and no factory: out of the game, and their cities with them.
			var board = new Board(9, 9, new Player(1, 1), new Player(2, 2), new Player(3, 3));
			board.AddUnit("Infantry", board.Players[0], 0, 8);
			board.AddUnit("Infantry", board.Players[1], 1, 8);
			board.AddBuilding(BuildingType.City, board.Players[0], 0, 0);
			board.AddBuilding(BuildingType.City, board.Players[0], 0, 1);
			board.AddBuilding(BuildingType.City, board.Players[2], 2, 0);
			board.AddBuilding(BuildingType.City, board.Players[2], 2, 1);
			var session = new GameSession(board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog) { Rules = new MatchRules(CaptureLimit: 2) };

			Assert.IsTrue(session.CheckForGameOver());

			Assert.IsTrue(board.Players[2].Defeated);
			Assert.AreEqual("Capture limit reached: Player 1 wins, with 2 buildings.\n" + board.Players[2].DefeatReason, session.GameOverMessage);
		}

		[TestMethod]
		public void TheLastSideLeft_WinsAsUsual_EvenAtTheLimit()
		{
			var board = new Board(9, 9, new Player(1, 1), new Player(2, 2));
			board.AddUnit("Infantry", board.Players[0], 0, 8);
			board.AddBuilding(BuildingType.City, board.Players[0], 0, 0);
			var session = new GameSession(board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog) { Rules = new MatchRules(CaptureLimit: 1) };

			Assert.IsTrue(session.CheckForGameOver());

			StringAssert.StartsWith(session.GameOverMessage, "Player 1 wins on day 1!");
		}
	}
}
