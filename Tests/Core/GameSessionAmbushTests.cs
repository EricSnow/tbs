using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// Ambush (#185): with fog of war, a unit whose route meets a hidden enemy stops on the
	/// last tile before it, its turn ends, and it carries out none of the rest of its orders.
	/// </summary>
	[TestClass]
	public class GameSessionAmbushTests
	{
		private static readonly Point Start = new Point(1, 1);
		private static readonly Point Hidden = new Point(4, 1);
		private static readonly Point BeforeHidden = new Point(3, 1);
		private static readonly Point Beyond = new Point(6, 1);

		private Player _red;
		private Player _blue;
		private Board _board;
		private Unit _hidden;

		/// <summary>
		/// A corridor of plains along y = 1 between two rows of sea, so ground units have one
		/// way along it, with a wood at (4, 1) and a blue Infantry hiding in it.
		/// </summary>
		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(10, 3, _red, _blue);
			for (var x = 0; x < 10; ++x)
			{
				_board.Set(x, 0, "Sea");
				_board.Set(x, 2, "Sea");
			}
			_board.Set(Hidden.X, Hidden.Y, "Wood");
			_hidden = _board.AddUnit("Infantry", _blue, Hidden.X, Hidden.Y);
		}

		private GameSession Foggy() =>
			new GameSession(_board.Players, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog) { IsFoggy = true };

		/// <summary>Selects a unit and carries out a choice of the menu opened on a tile.</summary>
		private static string Order(GameSession session, Unit unit, string action, Point tile)
		{
			session.Select(unit);
			var menu = session.MenuForSelectedUnit(tile);
			Assert.IsNotNull(menu, "the player sees nothing in the way");
			return session.Execute(menu.Context, action, tile);
		}

		private void AssertAmbushed(Unit unit, GameSession session, Point stop)
		{
			Assert.AreEqual(stop, unit.Position, "stops before the hidden enemy");
			Assert.IsTrue(unit.Moved, "its turn ends");
			Assert.IsNull(session.SelectedUnit);
			Assert.AreEqual(100, _hidden.Life, "the hidden enemy is unharmed");
			Assert.AreSame(_hidden, session.VisibleUnitAt(Hidden), "and now seen");
		}

		[TestMethod]
		public void Move_StopsBeforeAHiddenEnemy()
		{
			var tank = _board.AddUnit("Tank", _red, Start.X, Start.Y);
			var session = Foggy();

			Order(session, tank, GameSession.ActionMove, Beyond);

			AssertAmbushed(tank, session, BeforeHidden);
			Assert.AreEqual(70 - 2, tank.Gas, "it uses the gas of the way it went");
		}

		[TestMethod]
		public void Move_OntoAHiddenEnemy_StopsTheTileBefore()
		{
			var tank = _board.AddUnit("Tank", _red, Start.X, Start.Y);
			var session = Foggy();

			Order(session, tank, GameSession.ActionMove, Hidden);

			AssertAmbushed(tank, session, BeforeHidden);
		}

		[TestMethod]
		public void Move_WithNoHiddenEnemyInTheWay_GetsThere()
		{
			var tank = _board.AddUnit("Tank", _red, 6, 1);
			var session = Foggy();

			Order(session, tank, GameSession.ActionMove, new Point(9, 1));

			Assert.AreEqual(new Point(9, 1), tank.Position);
		}

		[TestMethod]
		public void MoveDefend_DoesntDefendAfterAnAmbush()
		{
			var tank = _board.AddUnit("Tank", _red, Start.X, Start.Y);
			var session = Foggy();

			Order(session, tank, GameSession.ActionMoveDefend, Beyond);

			AssertAmbushed(tank, session, BeforeHidden);
			Assert.IsFalse(tank.Defending);
		}

		[TestMethod]
		public void Attack_DoesntAttackAfterAnAmbush()
		{
			var tank = _board.AddUnit("Tank", _red, Start.X, Start.Y);
			_board.AddBuilding(BuildingType.City, _red, 7, 1); // so that red sees the enemy on it
			var target = _board.AddUnit("Infantry", _blue, 7, 1);
			var session = Foggy();
			session.Select(tank);
			Assert.AreEqual(GameSession.ContextDirectAttack, session.MenuForSelectedUnit(target.Position).Context);

			Order(session, tank, GameSession.ActionAttack, target.Position);

			AssertAmbushed(tank, session, BeforeHidden);
			Assert.AreEqual(100, target.Life, "the target is untouched");
			Assert.AreEqual(6, tank.Ammo);
		}

		[TestMethod]
		public void Capture_DoesntCaptureAfterAnAmbush()
		{
			_board.Units.Remove(_hidden);
			_hidden = _board.AddUnit("Infantry", _blue, 3, 1);
			_board.Set(3, 1, "Wood");
			var city = _board.AddBuilding(BuildingType.City, null, 4, 1);
			_board.Set(4, 1, "Plains");
			var infantry = _board.AddUnit("Infantry", _red, Start.X, Start.Y);
			var session = Foggy();

			Order(session, infantry, GameSession.ActionCapture, city.Position);

			Assert.AreEqual(new Point(2, 1), infantry.Position);
			Assert.IsTrue(infantry.Moved);
			Assert.IsNull(city.Player);
			Assert.AreSame(_hidden, session.VisibleUnitAt(_hidden.Position));
		}

		[TestMethod]
		public void Drop_DoesntDropAfterAnAmbush()
		{
			var rig = _board.AddUnit("Rig", _red, Start.X, Start.Y);
			var aboard = _board.Catalog.Create("Infantry", _red, rig.Position);
			aboard.Board(rig);
			var session = Foggy();

			var message = Order(session, rig, GameSession.ActionDrop, Beyond);

			Assert.IsNull(message);
			AssertAmbushed(rig, session, BeforeHidden);
			CollectionAssert.AreEqual(new[] { aboard }, rig.Cargo.ToList(), "still aboard");
			Assert.IsFalse(_board.Units.Contains(aboard));
		}

		[TestMethod]
		public void Board_DoesntBoardAfterAnAmbush()
		{
			var tank = _board.AddUnit("Tank", _red, Start.X, Start.Y);
			var copter = _board.AddUnit("Transport Copter", _red, Beyond.X, Beyond.Y);
			var session = Foggy();

			Order(session, tank, GameSession.ActionBoard, copter.Position);

			AssertAmbushed(tank, session, BeforeHidden);
			Assert.AreEqual(0, copter.Cargo.Count);
			Assert.IsTrue(_board.Units.Contains(tank), "still on the map");
		}

		[TestMethod]
		public void Merge_DoesntMergeAfterAnAmbush()
		{
			var tank = _board.AddUnit("Tank", _red, Start.X, Start.Y);
			var damaged = _board.AddUnit("Tank", _red, Beyond.X, Beyond.Y);
			damaged.Life = 50;
			var session = Foggy();

			Order(session, tank, GameSession.ActionMerge, damaged.Position);

			AssertAmbushed(tank, session, BeforeHidden);
			Assert.AreEqual(50, damaged.Life);
			Assert.IsTrue(_board.Units.Contains(tank), "still on the map");
		}

		[TestMethod]
		public void PathFor_EndsWhereTheAmbushStopsTheUnit()
		{
			var tank = _board.AddUnit("Tank", _red, Start.X, Start.Y);
			var session = Foggy();
			session.Select(tank);

			var path = session.PathFor(session.MenuForSelectedUnit(Beyond), Beyond);

			CollectionAssert.AreEqual(new[] { Start, new Point(2, 1), BeforeHidden }, path.ToList());
		}

		[TestMethod]
		public void PathFor_AlongTheSteeredPath_EndsWhereTheAmbushStopsTheUnit()
		{
			var tank = _board.AddUnit("Tank", _red, Start.X, Start.Y);
			var session = Foggy();
			session.Select(tank);
			session.UpdateMovePath(new Point(2, 1));
			session.UpdateMovePath(Beyond);

			var path = session.PathFor(session.MenuForSelectedUnit(Beyond), Beyond);

			CollectionAssert.AreEqual(new[] { Start, new Point(2, 1), BeforeHidden }, path.ToList());
		}

		[TestMethod]
		public void Move_PastAHiddenEnemyOfAnAlly_IsNoAmbush()
		{
			_red.Team = Team.Eagles;
			_blue.Team = Team.Eagles;
			var tank = _board.AddUnit("Tank", _red, Start.X, Start.Y);
			var session = Foggy();

			Order(session, tank, GameSession.ActionMove, Beyond);

			Assert.AreEqual(Beyond, tank.Position, "allies let each other through");
		}
	}
}
