using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class AStarTests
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

		[TestMethod]
		public void FindPath_ToTheSameTile_IsNull()
		{
			var unit = _board.AddUnit("Infantry", _red, 1, 1);
			var pf = new AStar(_board.Battlefield, unit);

			Assert.IsNull(pf.FindPath(new Point(1, 1), new Point(1, 1)));
		}

		/// <summary>A map file can put a unit there (#173).</summary>
		[TestMethod]
		public void FindPath_FromTerrainTheUnitCantEnter_LeavesIt()
		{
			_board.Set(1, 1, "Sea");
			var pf = new AStar(_board.Battlefield, _board.AddUnit("Tank", _red, 1, 1));

			Assert.AreEqual(new Point(3, 1), pf.FindPath(new Point(1, 1), new Point(3, 1)).Last().Position);
			Assert.IsNull(pf.FindPath(new Point(3, 1), new Point(1, 1)), "but it can't come back");
		}

		[TestMethod]
		public void FindPath_OnPlains_IsAShortestPathWithoutTheStart()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);
			var pf = new AStar(_board.Battlefield, unit);

			var path = pf.FindPath(new Point(0, 0), new Point(2, 1));

			Assert.AreEqual(3, path.Count);
			Assert.AreEqual(new Point(2, 1), path.Last().Position);
			Assert.AreEqual(3f, path.Last().DistanceTraveled);
			Assert.IsFalse(path.Any(n => n.Position == new Point(0, 0)));
			for (var i = 1; i < path.Count; ++i)
				Assert.AreEqual(1, System.Math.Abs(path[i].Position.X - path[i - 1].Position.X) + System.Math.Abs(path[i].Position.Y - path[i - 1].Position.Y));
		}

		[TestMethod]
		public void FindPath_AddsTheInitialDistance()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);
			var pf = new AStar(_board.Battlefield, unit);

			Assert.AreEqual(4f, pf.FindPath(new Point(0, 0), new Point(2, 0), 2).Last().DistanceTraveled);
		}

		[TestMethod]
		public void FindPath_CountsTerrainCosts()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);
			_board.Set(1, 0, "Mountain");
			var pf = new AStar(_board.Battlefield, unit);

			Assert.AreEqual(2f, pf.FindPath(new Point(0, 0), new Point(1, 0)).Last().DistanceTraveled, "a mountain costs infantry 2");
		}

		[TestMethod]
		public void FindPath_KeepsItsCostsAfterAnotherSearch()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);
			var pf = new AStar(_board.Battlefield, unit);
			var path = pf.FindPath(new Point(0, 0), new Point(3, 0));

			pf.FindPath(new Point(0, 0), new Point(0, 1));

			CollectionAssert.AreEqual(new[] { 1f, 2f, 3f }, path.Select(n => n.DistanceTraveled).ToArray());
		}

		[TestMethod]
		public void FindPath_GoesAroundImpassableTerrain()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 1);
			_board.Set(1, 0, "Sea").Set(1, 1, "Sea");
			var pf = new AStar(_board.Battlefield, unit);

			var path = pf.FindPath(new Point(0, 1), new Point(2, 1));

			Assert.AreEqual(4, path.Count);
			Assert.IsFalse(path.Any(n => n.Position.X == 1 && n.Position.Y < 2));
		}

		[TestMethod]
		public void FindPath_ToAnUnreachableTile_IsNull()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);
			_board.Set(5, 4, "Sea").Set(4, 5, "Sea");
			var pf = new AStar(_board.Battlefield, unit);

			Assert.IsNull(pf.FindPath(new Point(0, 0), new Point(5, 5)));
		}

		[TestMethod]
		public void FindPath_DoesntPassThroughEnemiesButCanEndOnThem()
		{
			// A corridor of plains between seas, with an enemy in the middle.
			var board = new Board(5, 1, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Infantry", _blue, 2, 0);
			var pf = new AStar(board.Battlefield, unit);

			var toEnemy = pf.FindPath(new Point(0, 0), new Point(2, 0));
			Assert.IsTrue(toEnemy.Last().Occupied);
			Assert.IsNull(pf.FindPath(new Point(0, 0), new Point(4, 0)), "blocked by the enemy");
			Assert.IsNotNull(pf.FindPath(new Point(0, 0), new Point(4, 0), rules: new PathRules { ThroughEnemies = true }), "allowed through enemies");
		}

		[TestMethod]
		public void FindPath_ThroughFriendlyUnits_OnlyWhenAllowed()
		{
			var board = new Board(5, 1, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Tank", _red, 2, 0);
			var pf = new AStar(board.Battlefield, unit);

			var path = pf.FindPath(new Point(0, 0), new Point(4, 0));
			Assert.IsNotNull(path);
			Assert.IsTrue(path.Single(n => n.Position == new Point(2, 0)).Friendly);
			Assert.IsNull(pf.FindPath(new Point(0, 0), new Point(4, 0), rules: new PathRules { ThroughFriends = false }));
		}

		[TestMethod]
		public void FindPath_WithNoUnitsList_TreatsEveryTileAsEmpty()
		{
			var board = new Board(5, 1, _red);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			var pf = new AStar(new Battlefield(board.Terrains, board.Buildings, null), unit);

			var path = pf.FindPath(new Point(0, 0), new Point(4, 0));

			Assert.AreEqual(4f, path.Last().DistanceTraveled);
			Assert.IsTrue(path.All(n => !n.Occupied && !n.Friendly));
		}

		[TestMethod]
		public void FindPath_OnASharedTile_TheFirstUnitInTheListCounts()
		{
			// An enemy carrier listed before the unit it carries: the tile is an enemy's.
			var board = new Board(5, 1, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Lander", _blue, 2, 0);
			board.AddUnit("Infantry", _red, 2, 0);
			var pf = new AStar(board.Battlefield, unit);

			Assert.IsTrue(pf.FindPath(new Point(0, 0), new Point(2, 0)).Last().Occupied);
			Assert.IsNull(pf.FindPath(new Point(0, 0), new Point(4, 0)), "blocked by the enemy carrier");
		}

		[TestMethod]
		public void FindIntermediatePath_StopsOnceTheDistanceIsReached()
		{
			var board = new Board(8, 1, _red);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			var pf = new AStar(board.Battlefield, unit);

			var path = pf.FindIntermediatePath(new Point(0, 0), new Point(7, 0), 3);

			Assert.AreEqual(new Point(3, 0), path.Last().Position);
			Assert.AreEqual(3f, path.Last().DistanceTraveled);
		}

		[TestMethod]
		public void FindIntermediatePath_ReachesCloseTargets()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);
			var pf = new AStar(_board.Battlefield, unit);

			Assert.AreEqual(new Point(1, 0), pf.FindIntermediatePath(new Point(0, 0), new Point(1, 0), 3).Last().Position);
			Assert.IsNull(pf.FindIntermediatePath(new Point(0, 0), new Point(0, 0), 3));
		}

		[TestMethod]
		public void FindIntermediatePath_ToAnUnreachableTile_IsNull()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);
			_board.Set(5, 4, "Sea").Set(4, 5, "Sea");
			var pf = new AStar(_board.Battlefield, unit);

			Assert.IsNull(pf.FindIntermediatePath(new Point(0, 0), new Point(5, 5), 20));
		}
	}
}
