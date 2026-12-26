using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Saves;
using TBS.Core.Session;
using TBS.Tests.Core.Saves;

namespace TBS.Tests.Core
{
	/// <summary>Several people playing on one computer, taking turns (#178).</summary>
	[TestClass]
	public class HotSeatTests
	{
		private static readonly Terrain[] TerrainTypes = GameData.CreateTerrains();

		/// <summary>A game in which each player has a headquarters and an Infantry, on its own row.</summary>
		private static GameSession GameOf(params Player[] players)
		{
			var board = new Board(9, players.Length, players);
			for (var i = 0; i < players.Length; ++i)
			{
				board.AddBuilding(BuildingType.Headquarter, players[i], 0, i);
				board.AddUnit("Infantry", players[i], 4, i);
			}
			return board.Session();
		}

		private static Point InfantryOf(GameSession session, int playerNumber) =>
			session.Units.Single(u => u.Player.Number == playerNumber).Position;

		[TestMethod]
		public void TwoPeople_TakeTurns_AndTheComputerPlaysForNeither()
		{
			var session = GameOf(new Player(1, 1), new Player(2, 2));

			session.EndTurn();

			Assert.AreEqual(1, session.Turn);
			Assert.AreEqual(2, session.CurrentPlayerNumber);
			Assert.IsFalse(session.IsAITurn);
			Assert.IsTrue(session.CanSave);
			Assert.AreEqual(new Point(4, 1), InfantryOf(session, 2));

			session.EndTurn();

			Assert.AreEqual(2, session.Turn);
			Assert.AreEqual(1, session.CurrentPlayerNumber);
			Assert.AreEqual(new Point(4, 0), InfantryOf(session, 1));
		}

		[TestMethod]
		public void TheComputer_PlaysOnlyItsOwnTurn_BetweenTwoPeople()
		{
			var session = GameOf(new Player(1, 1), new PlayerAI(2, 2), new Player(3, 3));

			session.EndTurn();

			Assert.AreEqual(1, session.Turn);
			Assert.AreEqual(3, session.CurrentPlayerNumber);
			Assert.IsFalse(session.IsAITurn);
			Assert.IsFalse(session.IsGameOver);
		}

		[TestMethod]
		public void WhenOnePersonIsOut_TheOtherPersonWins()
		{
			var red = new Player(1, 1);
			var blue = new Player(2, 2);
			var board = new Board(5, 5, red, blue);
			board.AddUnit("Infantry", red, 0, 0);
			var session = board.Session();

			Assert.IsTrue(session.CheckForGameOver());
			StringAssert.StartsWith(session.GameOverMessage, "Player 1 wins on day 1!\nPlayer 2 has no units");
		}

		[TestMethod]
		public void SavingAndLoading_InTheSecondPersonsTurn_KeepsBothPeople()
		{
			var session = GameOf(new Player(1, 1), new Player(2, 2));
			session.EndTurn();

			var saved = SavedGameJson.Write(SavedGameWriter.Write(session, TerrainTypes));
			var loaded = SavedGameLoader.Load(SavedGameJson.Read(saved), TerrainTypes, TestData.Catalog(), DecisionFactory.CreateDefault());

			Assert.AreEqual(GameDescription.Of(session), GameDescription.Of(loaded));
			Assert.AreEqual(2, loaded.CurrentPlayerNumber);
			Assert.IsFalse(loaded.Players.Any(p => p is PlayerAI));
			Assert.IsFalse(loaded.IsAITurn);
		}
	}
}
