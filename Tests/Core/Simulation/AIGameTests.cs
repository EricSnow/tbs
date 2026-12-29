using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;
using TBS.Core.Maps;

namespace TBS.Tests.Core.Simulation
{
	[TestClass]
	public class AIGameTests
	{
		private static readonly DecisionFactory Decisions = DecisionFactory.CreateDefault();

		private readonly AIStandIn _first = new AIStandIn(1, 1, Decisions);
		private readonly AIStandIn _second = new AIStandIn(2, 2, Decisions, 1500);

		/// <summary>A row of sea, with an island of one tile at each of <paramref name="islands"/>.</summary>
		private Board Islands(int width, params int[] islands)
		{
			var board = new Board(width, 1, _first, _second);
			for (var x = 0; x < width; x++)
				board.Set(x, 0, islands.Contains(x) ? "Plains" : "Sea");
			return board;
		}

		[TestMethod]
		public void OnABundledMap_EveryPlayerIsAnAIThatTheGameCountsAsAPerson()
		{
			var game = AIGame.OnBundledMap("0 - Testmap");

			Assert.IsTrue(game.Session.Players.All(p => p is AIStandIn && !p.IsAI));
			Assert.IsTrue(game.Session.IsAITurn);
			Assert.AreEqual(0, game.LastProgressDay);
		}

		[TestMethod]
		public void AUnitThatMoves_IsProgress_AndPlayStopsAfterTheLastDay()
		{
			var board = new Board(12, 1, _first, _second);
			board.AddUnit("Tank", _first, 0, 0);
			board.AddBuilding(BuildingType.Headquarter, _second, 11, 0);
			board.AddUnit("Infantry", _second, 11, 0);
			var game = new AIGame(board.Session());

			game.Play(1, 10);

			Assert.AreEqual(1, game.LastProgressDay);
			Assert.AreEqual(2, game.Session.Turn);
			Assert.IsFalse(game.IsJammedFor(1));
		}

		[TestMethod]
		public void UnitsThatCannotMove_AreJammedOnceTenWholeDaysHaveGoneBy()
		{
			var board = Islands(5, 0, 4);
			board.AddUnit("Infantry", _first, 0, 0);
			board.AddUnit("Infantry", _second, 4, 0);
			var game = new AIGame(board.Session());

			game.Play(100, 10);

			Assert.AreEqual(0, game.LastProgressDay);
			Assert.AreEqual(11, game.Session.Turn);
			Assert.IsTrue(game.IsJammedFor(10));
			Assert.IsFalse(game.IsJammedFor(11));
			Assert.IsTrue(game.Session.IsAITurn, "The game goes on with AI players only.");
		}

		[TestMethod]
		public void BuyingAUnit_IsProgress()
		{
			var board = Islands(5, 0, 4);
			board.AddUnit("Infantry", _first, 0, 0);
			board.AddBuilding(BuildingType.Factory, _second, 4, 0);
			var game = new AIGame(board.Session());

			game.Play(100, 10);

			// The new unit can't leave its island, and stands on the only factory.
			Assert.AreEqual(1, _second.Units.Count);
			Assert.AreEqual(1, game.LastProgressDay);
			Assert.AreEqual(12, game.Session.Turn);
		}

		[TestMethod]
		public void AGameThatIsOver_IsNotPlayedOn()
		{
			var board = new Board(3, 1, _first, _second);
			board.AddUnit("Tank", _first, 0, 0);
			board.AddUnit("Infantry", _second, 1, 0).Life = 10;
			var game = new AIGame(board.Session());

			game.Play(100, 10);

			Assert.IsFalse(game.Session.IsAITurn);
			Assert.AreEqual(1, game.Session.Turn);
		}
	}
}
