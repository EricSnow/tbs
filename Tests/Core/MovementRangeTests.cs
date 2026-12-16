using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Pathfinding;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class MovementRangeTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(6, 6, _red, _blue);
		}

		private static int Cost(MovementRange range, int x, int y)
		{
			Assert.IsTrue(range.TryGetCost(new Point(x, y), out var cost), $"({x}, {y}) should be reachable");
			return cost;
		}

		[TestMethod]
		public void OnPlains_CostsTheDistanceAndTheStartIsFree()
		{
			var unit = _board.AddUnit("Infantry", _red, 1, 1);

			var range = new MovementRange(_board.Terrains, _board.Units, unit, 10);

			Assert.AreEqual(new Point(1, 1), range.Start);
			Assert.AreEqual(0, Cost(range, 1, 1));
			Assert.AreEqual(1, Cost(range, 1, 2));
			Assert.AreEqual(7, Cost(range, 5, 4));
		}

		[TestMethod]
		public void LeavesOutTilesOverTheBudget()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);

			var range = new MovementRange(_board.Terrains, _board.Units, unit, 3);

			Assert.IsTrue(range.CanReach(new Point(2, 1)));
			Assert.IsTrue(range.CanReach(new Point(3, 0)));
			Assert.IsFalse(range.CanReach(new Point(3, 1)));
			Assert.IsFalse(range.TryGetCost(new Point(5, 5), out _));
		}

		[TestMethod]
		public void Tiles_AreTheOnesWithinTheBudget()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);

			var range = new MovementRange(_board.Terrains, _board.Units, unit, 1);

			CollectionAssert.AreEquivalent(new[] { new Point(0, 0), new Point(1, 0), new Point(0, 1) }, range.Tiles.ToList());
		}

		[TestMethod]
		public void IsEnemy_OnlyForAnotherPlayersUnitEvenOutOfReach()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _red, 1, 0);
			_board.AddUnit("Infantry", _blue, 5, 5);

			var range = new MovementRange(_board.Terrains, _board.Units, unit, 1);

			Assert.IsTrue(range.IsEnemy(new Point(5, 5)));
			Assert.IsFalse(range.IsEnemy(new Point(1, 0)), "a friend");
			Assert.IsFalse(range.IsEnemy(new Point(2, 2)), "nobody");
		}

		[TestMethod]
		public void CountsTerrainCosts()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);
			_board.Set(1, 0, "Mountain");

			var range = new MovementRange(_board.Terrains, _board.Units, unit, 10);

			Assert.AreEqual(2, Cost(range, 1, 0), "a mountain costs infantry 2");
			Assert.AreEqual(3, Cost(range, 2, 0), "through the mountain: 2 + 1");
		}

		[TestMethod]
		public void GoesAroundImpassableTerrainAndCantReachBehindIt()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 1);
			_board.Set(1, 0, "Sea").Set(1, 1, "Sea").Set(5, 4, "Sea").Set(4, 5, "Sea");

			var range = new MovementRange(_board.Terrains, _board.Units, unit, 20);

			Assert.IsFalse(range.CanReach(new Point(1, 1)), "sea");
			Assert.AreEqual(4, Cost(range, 2, 1), "round the sea");
			Assert.IsFalse(range.CanReach(new Point(5, 5)), "walled in by sea");
		}

		[TestMethod]
		public void DoesntPassThroughEnemiesButCanEndOnThem()
		{
			var board = new Board(5, 1, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Infantry", _blue, 2, 0);

			var range = new MovementRange(board.Terrains, board.Units, unit, 10);

			Assert.AreEqual(2, Cost(range, 2, 0));
			Assert.IsFalse(range.CanReach(new Point(3, 0)), "blocked by the enemy");
		}

		[TestMethod]
		public void PassesThroughFriendlyUnits()
		{
			var board = new Board(5, 1, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			var friend = board.AddUnit("Tank", _red, 2, 0);

			var range = new MovementRange(board.Terrains, board.Units, unit, 10);

			Assert.AreEqual(4, Cost(range, 4, 0));
			Assert.AreSame(friend, range.UnitAt(new Point(2, 0)));
			Assert.IsNull(range.UnitAt(new Point(3, 0)));
		}

		[TestMethod]
		public void CostsMatchAStarOnAMixedBoard()
		{
			var board = new Board(8, 8, _red, _blue);
			board.Set(2, 0, "Mountain").Set(2, 1, "Wood").Set(2, 2, "River").Set(2, 3, "Sea")
				.Set(5, 2, "Mountain").Set(5, 3, "Mountain").Set(5, 4, "Wood").Set(4, 6, "Sea").Set(6, 6, "Wasteland");
			var tank = board.AddUnit("Tank", _red, 0, 0);
			board.AddUnit("Infantry", _blue, 3, 4);
			board.AddUnit("Infantry", _blue, 6, 5);
			board.AddUnit("Infantry", _red, 1, 5);
			var astar = new AStar(board.Terrains, board.Units, tank);

			var range = new MovementRange(board.Terrains, board.Units, tank, 100);

			for (var y = 0; y < 8; ++y)
				for (var x = 0; x < 8; ++x)
				{
					if (x == 0 && y == 0)
						continue;
					var path = astar.FindPath(new Point(0, 0), new Point(x, y));
					var reached = range.TryGetCost(new Point(x, y), out var cost);
					Assert.AreEqual(path != null, reached, $"reachable ({x}, {y})");
					if (reached)
						Assert.AreEqual(path.Last().DistanceTraveled, cost, $"cost to ({x}, {y})");
				}
		}
	}
}
