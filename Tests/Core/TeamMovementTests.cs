using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Pathfinding;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Units pass through an ally's units, but never stop on them (#127). Red and blue are allies; green is alone.</summary>
	[TestClass]
	public class TeamMovementTests
	{
		private Player _red;
		private Player _blue;
		private Player _green;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1) { Team = Team.Wolves };
			_blue = new Player(2, 2) { Team = Team.Wolves };
			_green = new Player(3, 3);
		}

		/// <summary>A board one tile high, where the only way on is through whoever is in the way.</summary>
		private Board Corridor(int width) => new Board(width, 1, _red, _blue, _green);

		[TestMethod]
		public void MovementRange_PassesThroughAnAlly_ButCantStopThere()
		{
			var board = Corridor(5);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Tank", _blue, 1, 0);

			var range = new MovementRange(board.Terrains, board.Units, unit, 3);

			Assert.IsFalse(range.IsEnemy(new Point(1, 0)));
			Assert.IsFalse(range.CanStopOn(new Point(1, 0)));
			Assert.IsTrue(range.CanStopOn(new Point(2, 0)), "beyond the ally");
			Assert.IsTrue(range.CanStopOn(new Point(3, 0)));
		}

		[TestMethod]
		public void MovementRange_WithoutTeams_AnotherPlayerBlocksTheWay()
		{
			_red.Team = _blue.Team = Team.None;
			var board = Corridor(5);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Tank", _blue, 1, 0);

			Assert.IsFalse(new MovementRange(board.Terrains, board.Units, unit, 3).CanReach(new Point(2, 0)));
		}

		[TestMethod]
		public void AStar_FindsAPathThroughAnAlly_ButNotThroughAnEnemy()
		{
			var board = Corridor(5);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Tank", _blue, 1, 0);
			board.AddUnit("Tank", _green, 3, 0);
			var paths = new AStar(board.Terrains, board.Units, unit);

			var path = paths.FindPath(unit.Position, new Point(2, 0));

			CollectionAssert.AreEqual(new[] { new Point(1, 0), new Point(2, 0) }, path.Select(n => n.Position).ToArray());
			Assert.IsTrue(path[0].Friendly);
			Assert.IsFalse(path[0].Occupied);
			Assert.IsNull(paths.FindPath(unit.Position, new Point(4, 0)), "behind the enemy");
		}

		[TestMethod]
		public void InAGame_AUnitMovesPastAnAlly_AndIsntOfferedItsTile()
		{
			var board = Corridor(9);
			var infantry = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Infantry", _blue, 1, 0);
			board.AddUnit("Infantry", _green, 8, 0);
			var session = Select(board, infantry);

			Assert.IsNull(session.MenuForSelectedUnit(new Point(1, 0)), "the ally's tile");
			session.UpdateMovePath(new Point(2, 0));
			Assert.AreEqual(2, session.MovePath.Count);
			session.Execute(session.MenuForSelectedUnit(new Point(2, 0)).Context, GameSession.ActionMove, new Point(2, 0));

			Assert.AreEqual(new Point(2, 0), infantry.Position);
		}

		[TestMethod]
		public void InAGame_AnEnemyBehindAnAlly_IsAttackedFromAFreeTile()
		{
			var board = new Board(9, 9, _red, _blue, _green);
			var tank = board.AddUnit("Tank", _red, 0, 0);
			var ally = board.AddUnit("Infantry", _blue, 1, 0);
			var enemy = board.AddUnit("Infantry", _green, 2, 0);
			var session = Select(board, tank);

			session.UpdateMovePath(ally.Position);
			session.UpdateMovePath(enemy.Position);
			session.Execute(session.MenuForSelectedUnit(enemy.Position).Context, GameSession.ActionAttack, enemy.Position);

			Assert.AreEqual(new Point(2, 1), tank.Position, "beside the enemy, not on the ally");
			Assert.IsTrue(enemy.Life < Unit.MaxLife);
			Assert.AreEqual(Unit.MaxLife, ally.Life);
		}

		[TestMethod]
		public void InAGame_AnEnemyOnlyReachableFromTheAllysTile_CantBeAttacked()
		{
			var board = Corridor(3);
			var tank = board.AddUnit("Tank", _red, 0, 0);
			board.AddUnit("Infantry", _blue, 1, 0);
			board.AddUnit("Infantry", _green, 2, 0);

			var session = Select(board, tank);

			Assert.AreNotEqual(2, session.AvailableAttacks[0, 2]);
		}

		private static GameSession Select(Board board, Unit unit)
		{
			var session = board.Session();
			session.Select(unit);
			return session;
		}
	}
}
