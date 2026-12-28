using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Pathfinding;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>The tiles a unit goes through when it moves (#148), on a 3×3 board of plains.</summary>
	[TestClass]
	public class MoveRouteTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;
		private Unit _tank;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(3, 3, _red, _blue);
			_tank = _board.AddUnit("Tank", _red, 0, 0);
		}

		private Point[] RouteTo(int x, int y) => new MoveRoute(_board.Battlefield, _tank).To(new Point(x, y)).ToArray();

		/// <summary>The only way from the top left to the top right once the top middle and the centre are closed.</summary>
		private static readonly Point[] TheLongWayRound =
		{
			new Point(0, 0), new Point(0, 1), new Point(0, 2), new Point(1, 2), new Point(2, 2), new Point(2, 1), new Point(2, 0)
		};

		[TestMethod]
		public void To_AFreeTile_HasBothEndsAndTheTilesBetween()
		{
			CollectionAssert.AreEqual(new[] { new Point(0, 0), new Point(1, 0), new Point(2, 0) }, RouteTo(2, 0));
		}

		[TestMethod]
		public void To_TheUnitsOwnTile_IsJustThatTile()
		{
			CollectionAssert.AreEqual(new[] { new Point(0, 0) }, RouteTo(0, 0));
		}

		[TestMethod]
		public void To_GoesRoundTerrainTheUnitCantEnter()
		{
			_board.Set(1, 0, "Mountain").Set(1, 1, "Mountain");

			CollectionAssert.AreEqual(TheLongWayRound, RouteTo(2, 0));
		}

		[TestMethod]
		public void To_GoesRoundEnemies()
		{
			_board.AddUnit("Infantry", _blue, 1, 0);
			_board.AddUnit("Infantry", _blue, 1, 1);

			CollectionAssert.AreEqual(TheLongWayRound, RouteTo(2, 0));
		}

		[TestMethod]
		public void To_GoesThroughFriends()
		{
			_board.AddUnit("Infantry", _red, 1, 0);

			CollectionAssert.AreEqual(new[] { new Point(0, 0), new Point(1, 0), new Point(2, 0) }, RouteTo(2, 0));
		}

		[TestMethod]
		public void To_StillGoesRoundAnEnemyThatWasDestroyedAfterwards()
		{
			_board.Set(1, 1, "Mountain");
			var enemy = _board.AddUnit("Infantry", _blue, 1, 0);
			var route = new MoveRoute(_board.Battlefield, _tank);

			_board.Units.Remove(enemy);
			_tank.Move(new Point(2, 0), 0);

			CollectionAssert.AreEqual(TheLongWayRound, route.To(_tank.Position).ToArray());
		}

		[TestMethod]
		public void To_ATileWithNoRoute_IsAStraightLine()
		{
			_board.Set(1, 0, "Sea").Set(1, 1, "Sea").Set(1, 2, "Sea");

			CollectionAssert.AreEqual(new[] { new Point(0, 0), new Point(2, 0) }, RouteTo(2, 0));
		}
	}
}
