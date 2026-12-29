using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	[TestClass]
	public class BattlefieldTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;
		private Battlefield _battlefield;

		[TestInitialize]
		public void CreateBattlefield()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(4, 3, _red, _blue);
			_battlefield = _board.Battlefield;
		}

		[TestMethod]
		public void WidthAndHeight_AreTheMaps()
		{
			Assert.AreEqual(4, _battlefield.Width);
			Assert.AreEqual(3, _battlefield.Height);
		}

		[TestMethod]
		[DataRow(0, 1, true, DisplayName = "inside the left edge")]
		[DataRow(-1, 1, false, DisplayName = "outside the left edge")]
		[DataRow(3, 1, true, DisplayName = "inside the right edge")]
		[DataRow(4, 1, false, DisplayName = "outside the right edge")]
		[DataRow(1, 0, true, DisplayName = "inside the top edge")]
		[DataRow(1, -1, false, DisplayName = "outside the top edge")]
		[DataRow(1, 2, true, DisplayName = "inside the bottom edge")]
		[DataRow(1, 3, false, DisplayName = "outside the bottom edge")]
		public void Contains_OnlyTilesOnTheMap(int x, int y, bool expected)
		{
			Assert.AreEqual(expected, _battlefield.Contains(new Point(x, y)));
		}

		[TestMethod]
		public void TerrainAt_IsTheTilesTerrain()
		{
			_board.Set(3, 1, "Wood");

			Assert.AreEqual("Wood", _battlefield.TerrainAt(new Point(3, 1)).Type);
			Assert.AreEqual("Plains", _battlefield.TerrainAt(new Point(1, 2)).Type);
		}

		[TestMethod]
		public void BuildingAt_IsNullWithoutABuilding()
		{
			var city = _board.AddBuilding(BuildingType.City, null, 3, 1);

			Assert.AreSame(city, _battlefield.BuildingAt(new Point(3, 1)));
			Assert.IsNull(_battlefield.BuildingAt(new Point(1, 2)));
		}

		[TestMethod]
		public void UnitAt_FollowsTheUnits()
		{
			var tank = _board.AddUnit("Tank", _red, 3, 1);
			Assert.AreSame(tank, _battlefield.UnitAt(new Point(3, 1)));
			Assert.IsNull(_battlefield.UnitAt(new Point(1, 2)), "an empty tile");

			tank.Move(new Point(2, 1), 0);
			Assert.IsNull(_battlefield.UnitAt(new Point(3, 1)), "it moved away");
			Assert.AreSame(tank, _battlefield.UnitAt(new Point(2, 1)));

			_board.Units.Remove(tank);
			Assert.IsNull(_battlefield.UnitAt(new Point(2, 1)), "it left the map");
		}

		[TestMethod]
		public void AllBuildings_AreInReadingOrder()
		{
			var last = _board.AddBuilding(BuildingType.City, null, 0, 2);
			var second = _board.AddBuilding(BuildingType.Factory, _red, 3, 0);
			var third = _board.AddBuilding(BuildingType.City, null, 1, 1);
			var first = _board.AddBuilding(BuildingType.Headquarter, _red, 1, 0);

			CollectionAssert.AreEqual(new[] { first, second, third, last }, _battlefield.AllBuildings.ToList());
		}

		[TestMethod]
		public void AllBuildings_IsEmptyWithoutBuildings()
		{
			Assert.IsFalse(_battlefield.AllBuildings.Any());
		}

		// ----- Units leaving the map (#181)

		[TestMethod]
		public void Attack_NobodyDestroyed_BothStayOnTheMap()
		{
			var tank = _board.AddUnit("Tank", _red, 1, 1);
			var other = _board.AddUnit("Tank", _blue, 2, 1);

			_battlefield.Attack(tank, other);

			Assert.IsTrue(other.Life < 100, "the attack hit");
			CollectionAssert.AreEquivalent(new[] { tank, other }, _battlefield.Units.ToList());
		}

		[TestMethod]
		public void Attack_TargetDestroyed_LeavesTheMap()
		{
			var tank = _board.AddUnit("Tank", _red, 1, 1);
			var infantry = _board.AddUnit("Infantry", _blue, 2, 1);
			infantry.Life = 1;

			_battlefield.Attack(tank, infantry);

			Assert.IsTrue(infantry.Life <= 0, "destroyed");
			CollectionAssert.AreEqual(new[] { tank }, _battlefield.Units.ToList());
			CollectionAssert.DoesNotContain(_blue.Units.ToList(), infantry);
		}

		[TestMethod]
		public void Attack_AttackerDestroyedByTheCounterAttack_LeavesTheMap()
		{
			var infantry = _board.AddUnit("Infantry", _red, 1, 1);
			var tank = _board.AddUnit("Tank", _blue, 2, 1);
			infantry.Life = 1;

			_battlefield.Attack(infantry, tank);

			Assert.IsTrue(infantry.Life <= 0, "destroyed");
			CollectionAssert.AreEqual(new[] { tank }, _battlefield.Units.ToList());
		}

		[TestMethod]
		public void Attack_BothDestroyed_BothLeaveTheMap()
		{
			var red = _board.AddUnit("Cruise Missile", _red, 1, 1);
			var blue = _board.AddUnit("Cruise Missile", _blue, 2, 1);
			var bystander = _board.AddUnit("Infantry", _red, 0, 0);

			_battlefield.Attack(red, blue);

			CollectionAssert.AreEqual(new[] { bystander }, _battlefield.Units.ToList());
		}

		[TestMethod]
		public void Board_LeavesTheMapForTheCarrier()
		{
			var infantry = _board.AddUnit("Infantry", _red, 1, 1);
			var copter = _board.AddUnit("Transport Copter", _red, 2, 1);

			_battlefield.Board(infantry, copter);

			CollectionAssert.AreEqual(new[] { copter }, _battlefield.Units.ToList());
			CollectionAssert.AreEqual(new[] { infantry }, copter.Cargo.ToList());
			Assert.AreEqual(copter.Position, infantry.Position);
			Assert.IsNull(_battlefield.UnitAt(new Point(1, 1)));
		}

		[TestMethod]
		public void Board_AnEnemyCarrier_Throws_AndTheUnitStaysOnTheMap()
		{
			var infantry = _board.AddUnit("Infantry", _blue, 1, 1);
			var copter = _board.AddUnit("Transport Copter", _red, 2, 1);

			Assert.ThrowsExactly<System.InvalidOperationException>(() => _battlefield.Board(infantry, copter));

			CollectionAssert.AreEquivalent(new[] { infantry, copter }, _battlefield.Units.ToList());
		}

		[TestMethod]
		public void Drop_PutsThePlannedUnitsBackOnTheMap()
		{
			var copter = _board.AddUnit("Transport Copter", _red, 1, 1);
			var infantry = _board.AddUnit("Infantry", _red, 1, 1);
			var mech = _board.AddUnit("Mech", _red, 1, 1);
			_battlefield.Board(infantry, copter);
			_battlefield.Board(mech, copter);
			var plan = copter.PlanDrop(copter.Position, _battlefield);

			_battlefield.Drop(plan);

			Assert.AreEqual(2, plan.Count);
			CollectionAssert.AreEquivalent(new[] { copter, infantry, mech }, _battlefield.Units.ToList());
			Assert.AreEqual(0, copter.Cargo.Count);
			foreach (var (unit, tile) in plan)
				Assert.AreSame(unit, _battlefield.UnitAt(tile));
		}

		[TestMethod]
		public void Drop_AnEmptyPlan_ChangesNothing()
		{
			var copter = _board.AddUnit("Transport Copter", _red, 1, 1);

			_battlefield.Drop(new (Unit, Point)[0]);

			CollectionAssert.AreEqual(new[] { copter }, _battlefield.Units.ToList());
		}

		[TestMethod]
		public void Merge_TheUnitLeavesTheMap_TheOtherGetsItsLife()
		{
			var hurt = _board.AddUnit("Infantry", _red, 1, 1);
			var other = _board.AddUnit("Infantry", _red, 2, 1);
			hurt.Life = 30;
			other.Life = 40;

			_battlefield.Merge(hurt, other);

			Assert.AreEqual(70, other.Life);
			CollectionAssert.AreEqual(new[] { other }, _battlefield.Units.ToList());
		}

		[TestMethod]
		public void Merge_NotAllowed_Throws_AndBothStayOnTheMap()
		{
			var infantry = _board.AddUnit("Infantry", _red, 1, 1);
			var tank = _board.AddUnit("Tank", _red, 2, 1);
			tank.Life = 50;

			Assert.ThrowsExactly<System.InvalidOperationException>(() => _battlefield.Merge(infantry, tank));

			CollectionAssert.AreEquivalent(new[] { infantry, tank }, _battlefield.Units.ToList());
		}

		[TestMethod]
		public void Buy_PaysAndPutsTheUnitOnTheMap_DoneForTheTurn()
		{
			var price = _board.Catalog.Definition("Infantry").Price;
			_red.Money = price + 5;

			var infantry = _battlefield.Buy(_board.Catalog, "Infantry", _red, new Point(2, 1));

			Assert.AreEqual(5, _red.Money);
			Assert.AreEqual("Infantry", infantry.Type);
			Assert.AreSame(_red, infantry.Player);
			Assert.IsTrue(infantry.Moved);
			Assert.AreSame(infantry, _battlefield.UnitAt(new Point(2, 1)));
			CollectionAssert.Contains(_red.Units.ToList(), infantry);
		}

		[TestMethod]
		public void Buy_TooExpensive_Null_AndNothingChanges()
		{
			_red.Money = _board.Catalog.Definition("Infantry").Price - 1;

			Assert.IsNull(_battlefield.Buy(_board.Catalog, "Infantry", _red, new Point(2, 1)));

			Assert.AreEqual(_board.Catalog.Definition("Infantry").Price - 1, _red.Money);
			Assert.AreEqual(0, _battlefield.Units.Count);
		}

		[TestMethod]
		public void Buy_UnknownType_Null()
		{
			_red.Money = 1000000;

			Assert.IsNull(_battlefield.Buy(_board.Catalog, "Spaceship", _red, new Point(2, 1)));

			Assert.AreEqual(0, _battlefield.Units.Count);
		}

		[TestMethod]
		public void Destroy_TheUnitAndItsCargoLeaveTheGame()
		{
			var copter = _board.AddUnit("Transport Copter", _red, 1, 1);
			var infantry = _board.AddUnit("Infantry", _red, 1, 1);
			var other = _board.AddUnit("Infantry", _red, 2, 1);
			_battlefield.Board(infantry, copter);

			_battlefield.Destroy(copter);

			CollectionAssert.AreEqual(new[] { other }, _battlefield.Units.ToList());
			CollectionAssert.AreEqual(new[] { other }, _red.Units.ToList());
		}

		[TestMethod]
		public void RemoveUnitsOf_OnlyThatPlayersUnitsLeaveTheMap()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			var blue = _board.AddUnit("Infantry", _blue, 1, 1);
			_board.AddUnit("Tank", _red, 2, 1);

			_battlefield.RemoveUnitsOf(_red);

			CollectionAssert.AreEqual(new[] { blue }, _battlefield.Units.ToList());
		}

		[TestMethod]
		public void Restore_PutsBackTheUnitsInTheirOrder()
		{
			var first = _board.AddUnit("Infantry", _red, 0, 0);
			var second = _board.AddUnit("Infantry", _blue, 1, 1);
			_board.AddUnit("Tank", _red, 2, 1);

			_battlefield.Restore(new[] { second, first });

			CollectionAssert.AreEqual(new[] { second, first }, _battlefield.Units.ToList());
		}

		[TestMethod]
		public void ASessionsBattlefield_IsItsMapAndUnits()
		{
			var city = _board.AddBuilding(BuildingType.City, null, 3, 1);
			var session = _board.Session();

			Assert.AreSame(session.Units, session.Battlefield.Units);
			Assert.AreSame(city, session.Battlefield.BuildingAt(new Point(3, 1)));
			Assert.AreEqual(session.Width, session.Battlefield.Width);
			Assert.AreEqual(session.Height, session.Battlefield.Height);
		}
	}
}
