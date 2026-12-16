using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// A unit attacks from its own tile or from a free tile it can reach, never from a
	/// tile another unit is on (#110). The infantry here has 3 moves.
	/// </summary>
	[TestClass]
	public class GameSessionAttackMoveTests
	{
		private Player _red;
		private Player _blue;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
		}

		[TestMethod]
		public void AnEnemyBehindAFriendInACorridor_IsNotATarget()
		{
			var board = new Board(5, 1, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			var friend = board.AddUnit("Tank", _red, 1, 0);
			board.AddUnit("Infantry", _blue, 2, 0);
			var session = Select(board, unit);

			Hover(session, (1, 0), (2, 0));

			Assert.AreNotEqual(2, session.AvailableAttacks[0, 2]);
			Assert.IsNull(session.MenuForSelectedUnit(new Point(2, 0)));
			Assert.IsNull(session.ForecastAt(new Point(2, 0)));

			friend.Position = new Point(4, 0);
			session.Select(unit);
			Assert.AreEqual(2, session.AvailableAttacks[0, 2], "a target once the friend has left");
		}

		[TestMethod]
		public void AnEnemyOnlyALongDetourReaches_IsNotATarget()
		{
			var board = new Board(6, 6, _red, _blue);
			board.Set(2, 0, "Sea").Set(3, 0, "Sea").Set(2, 2, "Sea").Set(2, 3, "Sea");
			var unit = board.AddUnit("Infantry", _red, 1, 1);
			board.AddUnit("Tank", _red, 2, 1);
			board.AddUnit("Infantry", _blue, 3, 1);
			var session = Select(board, unit);

			Hover(session, (2, 1), (3, 1));

			Assert.AreNotEqual(2, session.AvailableAttacks[1, 3], "(3, 2) is 7 moves away");
			Assert.IsNull(session.MenuForSelectedUnit(new Point(3, 1)));
		}

		[TestMethod]
		[DataRow(false, DisplayName = "Straight to the enemy")]
		[DataRow(true, DisplayName = "Tile by tile, over the friend")]
		public void AttackingPastAFriendInTheOpen_StopsOnAFreeTileInRange(bool tileByTile)
		{
			var board = new Board(7, 5, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 1, 2);
			var friend = board.AddUnit("Tank", _red, 2, 2);
			var enemy = board.AddUnit("Infantry", _blue, 3, 2);
			var session = Select(board, unit);

			if (tileByTile)
				Hover(session, (2, 2));
			Hover(session, (3, 2));

			Assert.AreEqual(new Point(3, 2), session.MovePath.Last().Position);
			Assert.IsTrue(session.MovePath[^2].DistanceTraveled <= unit.MovingDistance);

			Attack(session, 3, 2);

			Assert.AreEqual(new Point(2, 2), friend.Position);
			Assert.IsTrue(unit.Position == new Point(3, 1) || unit.Position == new Point(3, 3), $"{unit.Position}");
			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void AttackingPastAFriend_CanPassThroughIt()
		{
			// One row to go along, with the friend in it and a free tile behind the friend.
			var board = new Board(5, 1, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Tank", _red, 1, 0);
			var enemy = board.AddUnit("Infantry", _blue, 3, 0);
			var session = Select(board, unit);

			Hover(session, (1, 0), (2, 0), (3, 0));
			Attack(session, 3, 0);

			Assert.AreEqual(new Point(2, 0), unit.Position);
			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void Attacking_KeepsTheTileThePlayerSteeredTo()
		{
			var board = new Board(7, 5, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 1, 2);
			board.AddUnit("Infantry", _blue, 2, 3);
			var session = Select(board, unit);

			// (1, 3) comes first by rows and costs as much as (2, 2).
			Hover(session, (2, 2), (2, 3));
			Attack(session, 2, 3);
			Assert.AreEqual(new Point(2, 2), unit.Position);

			unit.Position = new Point(1, 2);
			unit.Moved = false;
			session.Select(unit);
			Hover(session, (1, 3), (2, 3));
			Attack(session, 2, 3);
			Assert.AreEqual(new Point(1, 3), unit.Position);
		}

		[TestMethod]
		public void AttackingWithoutAPreviewedPath_StillMovesNextToTheEnemy()
		{
			var board = new Board(5, 1, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			var enemy = board.AddUnit("Infantry", _blue, 3, 0);
			var session = Select(board, unit);

			Assert.IsTrue(session.ForecastAt(new Point(3, 0)).Value.Dealt > 0);
			Attack(session, 3, 0);

			Assert.AreEqual(new Point(2, 0), unit.Position);
			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void AttackingAnEnemyOnTerrainTheUnitCantEnter_MovesNextToIt()
		{
			var board = new Board(5, 1, _red, _blue);
			board.Set(3, 0, "Sea").Set(4, 0, "Sea");
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Battle Copter", _blue, 3, 0);
			var session = Select(board, unit);

			Hover(session, (3, 0));

			CollectionAssert.AreEqual(
				new[] { new Point(1, 0), new Point(2, 0), new Point(3, 0) },
				session.MovePath.Select(n => n.Position).ToArray());

			// The path starts again from the unit after ending on the enemy.
			Hover(session, (1, 0));
			Assert.AreEqual(new Point(1, 0), session.MovePath.Single().Position);

			Hover(session, (3, 0));
			Attack(session, 3, 0);
			Assert.AreEqual(new Point(2, 0), unit.Position);
		}

		private static GameSession Select(Board board, Unit unit)
		{
			var session = board.Session();
			session.Select(unit);
			return session;
		}

		/// <summary>Moves the cursor over tiles, one after the other.</summary>
		private static void Hover(GameSession session, params (int X, int Y)[] tiles)
		{
			foreach (var (x, y) in tiles)
				session.UpdateMovePath(new Point(x, y));
		}

		/// <summary>Clicks an enemy and chooses "Attack".</summary>
		private static void Attack(GameSession session, int x, int y)
		{
			var tile = new Point(x, y);
			var menu = session.MenuForSelectedUnit(tile);
			CollectionAssert.Contains(menu.Actions.ToList(), GameSession.ActionAttack);
			session.Execute(menu.Context, GameSession.ActionAttack, tile);
		}
	}
}
