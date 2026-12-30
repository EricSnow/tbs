using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class UnitTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(8, 8, _red, _blue);
		}

		[TestMethod]
		public void Move_ChangesPositionAndMarksTheUnitMoved()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);

			unit.Move(new Point(2, 1), 0);

			Assert.AreEqual(new Point(2, 1), unit.Position);
			Assert.IsTrue(unit.Moved);
		}

		[TestMethod]
		public void Move_WhenAlreadyMoved_DoesNothing()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);
			unit.Moved = true;

			unit.Move(new Point(2, 1), 0);

			Assert.AreEqual(Point.Zero, unit.Position);
		}

		[TestMethod]
		public void Defend_MarksTheUnitMovedAndDefending()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);

			unit.Defend();

			Assert.IsTrue(unit.Moved);
			Assert.IsTrue(unit.Defending);
		}

		[TestMethod]
		public void CanMove_ChecksMapEdgesTerrainAndOtherUnits()
		{
			var unit = _board.AddUnit("Infantry", _red, 1, 1);
			_board.AddUnit("Infantry", _blue, 3, 3);
			_board.Set(2, 2, "Sea");

			Assert.IsTrue(unit.CanMove(new Point(1, 2), _board.Battlefield));
			Assert.IsFalse(unit.CanMove(new Point(-1, 0), _board.Battlefield), "off the left edge");
			Assert.IsFalse(unit.CanMove(new Point(0, -1), _board.Battlefield), "off the top edge");
			Assert.IsFalse(unit.CanMove(new Point(8, 0), _board.Battlefield), "off the right edge");
			Assert.IsFalse(unit.CanMove(new Point(0, 8), _board.Battlefield), "off the bottom edge");
			Assert.IsFalse(unit.CanMove(new Point(2, 2), _board.Battlefield), "infantry can't enter the sea");
			Assert.IsFalse(unit.CanMove(new Point(3, 3), _board.Battlefield), "occupied");
			Assert.IsFalse(unit.CanMove(new Point(1, 1), _board.Battlefield), "its own tile is occupied");
		}

		[TestMethod]
		public void CanMoveAndAttack_OnlyForDirectUnits()
		{
			Assert.IsTrue(_board.AddUnit("Tank", _red, 0, 0).CanMoveAndAttack());
			Assert.IsFalse(_board.AddUnit("Artillery", _red, 1, 0).CanMoveAndAttack());
			Assert.IsFalse(_board.AddUnit("Anti-Tank", _red, 2, 0).CanMoveAndAttack());
		}

		[TestMethod]
		public void WeightFromType_IsTheMoveCostCappedByTheMovingDistance()
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			var mech = _board.AddUnit("Mech", _red, 1, 0);

			Assert.AreEqual(1, infantry.WeightFromType(_board.TerrainOf("Plains")));
			Assert.AreEqual(2, infantry.WeightFromType(_board.TerrainOf("Mountain")));
			Assert.AreEqual(-1, infantry.WeightFromType(_board.TerrainOf("Sea")));
			Assert.AreEqual(1, mech.WeightFromType(_board.TerrainOf("Mountain")));
		}

		[TestMethod]
		public void Damage_ScalesWithTheAttackersHealth()
		{
			var attacker = _board.AddUnit("Infantry", _red, 0, 0);
			var defender = _board.AddUnit("Infantry", _blue, 1, 0);
			_board.Set(1, 0, "Road"); // no defence stars (#85)

			Assert.AreEqual(55, attacker.Damage(defender, _board.Battlefield));

			attacker.Life = 45; // shows as 5 hit points
			Assert.AreEqual(27, attacker.Damage(defender, _board.Battlefield));
		}

		[TestMethod]
		public void Damage_UsesTheMainWeaponWhileItHasAmmo()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var enemyTank = _board.AddUnit("Tank", _blue, 1, 0);
			var infantry = _board.AddUnit("Infantry", _blue, 0, 1);
			_board.Set(1, 0, "Road").Set(0, 1, "Road"); // no defence stars (#85)

			Assert.AreEqual(55, tank.Damage(enemyTank, _board.Battlefield), "cannon against tanks");
			Assert.AreEqual(75, tank.Damage(infantry, _board.Battlefield), "machine gun against infantry");
		}

		[TestMethod]
		public void Damage_OutOfAmmo_ForecastsTheSecondaryWeaponHitThatAttackDoes()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var enemy = _board.AddUnit("Tank", _blue, 1, 0);
			_board.Set(1, 0, "Road"); // no defence stars (#85)
			for (var shot = 0; shot < 6; ++shot)
			{
				tank.Life = 100; // the enemy fires back
				enemy.Life = 100;
				tank.Attack(enemy, _board.Battlefield);
			}
			Assert.AreEqual(0, tank.Ammo, "six shells used up");
			tank.Life = 100;
			enemy.Life = 100;

			var forecast = tank.Damage(enemy, _board.Battlefield);
			tank.Attack(enemy, _board.Battlefield);

			Assert.AreEqual(8, forecast, "machine gun against tanks");
			Assert.AreEqual(100 - forecast, enemy.Life);
		}

		[TestMethod]
		public void Damage_IsZeroWhenTheUnitCantHurtTheTarget()
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			var fighter = _board.AddUnit("Fighter", _blue, 1, 0);
			var rig = _board.AddUnit("Rig", _red, 2, 0);

			Assert.AreEqual(0, infantry.Damage(fighter, _board.Battlefield));
			Assert.AreEqual(0, rig.Damage(fighter, _board.Battlefield));
		}

		[TestMethod]
		[DataRow("Tank", "Tank", true, DisplayName = "Main weapon")]
		[DataRow("Tank", "Infantry", true, DisplayName = "Secondary weapon, where the main one does 0")]
		[DataRow("Infantry", "Tank", true, DisplayName = "Secondary weapon only")]
		[DataRow("Fighter", "Tank", false, DisplayName = "- in the chart")]
		[DataRow("Infantry", "Bomber", false, DisplayName = "- in the chart, secondary weapon only")]
		[DataRow("Infantry", "Cruise Missile", true, DisplayName = "Destroyed by any attack")]
		[DataRow("Transport Copter", "Cruise Missile", false, DisplayName = "Unarmed")]
		public void CanHurt_DependsOnTheWeaponsAndTheDamageChart(string type, string otherType, bool expected)
		{
			var unit = _board.AddUnit(type, _red, 0, 0);

			Assert.AreEqual(expected, unit.CanHurt(_board.AddUnit(otherType, _blue, 5, 5)));
		}

		[TestMethod]
		[DataRow("Gunboat", "Cruiser", false, DisplayName = "No secondary weapon")]
		[DataRow("Gunboat", "Cruise Missile", false, DisplayName = "No secondary weapon, target destroyed by any attack")]
		[DataRow("Tank", "Tank", true, DisplayName = "Secondary weapon works on the target")]
		[DataRow("Tank", "Gunboat", false, DisplayName = "Secondary weapon does 0 to the target")]
		public void CanHurt_OutOfAmmo_OnlyWithTheSecondaryWeapon(string type, string otherType, bool expected)
		{
			var unit = _board.AddUnit(type, _red, 0, 0);
			var other = _board.AddUnit(otherType, _blue, 5, 5);
			var target = _board.AddUnit("Gunboat", _blue, 1, 0);
			Assert.IsTrue(unit.CanHurt(other), "with ammo");

			while (unit.Ammo > 0)
			{
				unit.Life = 100; // the target fires back
				target.Life = 100;
				unit.Attack(target, _board.Battlefield);
			}

			Assert.AreEqual(expected, unit.CanHurt(other));
		}

		[TestMethod]
		public void Attack_DamagesTheTargetAndTakesACounterattack()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var enemy = _board.AddUnit("Tank", _blue, 1, 0);
			_board.Set(0, 0, "Road").Set(1, 0, "Road"); // no defence stars (#85)

			tank.Attack(enemy, _board.Battlefield);

			Assert.AreEqual(45, enemy.Life);
			Assert.AreEqual(5, tank.Ammo);
			Assert.AreEqual(73, tank.Life, "counterattack at 5 hit points: 55 * 0.5");
			Assert.AreEqual(5, enemy.Ammo);
		}

		[TestMethod]
		public void Attack_ATargetDestroyed_HasNoLifeLeftAndDoesntFireBack()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var infantry = _board.AddUnit("Infantry", _blue, 1, 0);
			infantry.Life = 10;

			tank.Attack(infantry, _board.Battlefield);

			Assert.AreEqual(0, infantry.Life, "never below 0 (#182)");
			CollectionAssert.DoesNotContain(_blue.Units, infantry);
			Assert.AreEqual(100, tank.Life);
			Assert.AreEqual(6, tank.Ammo, "the machine gun");
		}

		[TestMethod]
		public void Attack_OutOfRange_DoesNothing()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var enemy = _board.AddUnit("Tank", _blue, 2, 0);

			tank.Attack(enemy, _board.Battlefield);

			Assert.AreEqual(100, enemy.Life);
			Assert.AreEqual(100, tank.Life);
		}

		[TestMethod]
		public void Attack_ByADeadUnit_DoesNothing()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var enemy = _board.AddUnit("Tank", _blue, 1, 0);
			tank.Life = 0;

			tank.Attack(enemy, _board.Battlefield);

			Assert.AreEqual(100, enemy.Life);
		}

		[TestMethod]
		public void Attack_IndirectUnitsDontCounterattackAtCloseRange()
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			var artillery = _board.AddUnit("Artillery", _blue, 1, 0);
			_board.Set(1, 0, "Road"); // no defence stars (#85)

			infantry.Attack(artillery, _board.Battlefield);

			Assert.AreEqual(90, artillery.Life);
			Assert.AreEqual(100, infantry.Life);
		}

		[TestMethod]
		public void Attack_ThatDestroysTheTarget_RemovesItFromItsPlayer()
		{
			var artillery = _board.AddUnit("Artillery", _red, 0, 0);
			var infantry = _board.AddUnit("Infantry", _blue, 2, 0);
			infantry.Life = 50;

			artillery.Attack(infantry, _board.Battlefield);

			Assert.IsTrue(infantry.Life <= 0);
			Assert.IsFalse(_blue.Units.Contains(infantry));
			Assert.AreEqual(5, artillery.Ammo);
		}

		[TestMethod]
		public void Die_RemovesTheUnit()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);

			unit.Die();

			Assert.IsFalse(_red.Units.Contains(unit));
		}

		[TestMethod]
		public void Capture_AnEnemyBuilding_NeutralizesItAndEndsTheTurn()
		{
			var city = _board.AddBuilding(BuildingType.City, _blue, 0, 0);
			var unit = _board.AddUnit("Infantry", _red, 0, 0);

			unit.Capture(city);

			Assert.IsNull(city.Player);
			Assert.IsTrue(unit.Moved);
		}

		[TestMethod]
		public void Capture_ANeutralBuilding_TakesItAndEndsTheTurn()
		{
			var city = _board.AddBuilding(BuildingType.City, null, 0, 0);
			var unit = _board.AddUnit("Infantry", _red, 0, 0);

			unit.Capture(city);

			Assert.AreSame(_red, city.Player);
			Assert.IsTrue(unit.Moved);
		}

		[TestMethod]
		public void Repair_AddsTwentyLife_AndCostsTheUnitsPriceForIt()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0); // 7000
			tank.Life = 50;
			_red.Money = 5000;

			var cost = tank.Repair();

			Assert.AreEqual(1400, cost);
			Assert.AreEqual(70, tank.Life);
			Assert.AreEqual(3600, _red.Money);
		}

		[TestMethod]
		public void Repair_WhenTheMoneyIsShortForTwentyLife_AddsTen()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			tank.Life = 50;
			_red.Money = 1399;

			Assert.AreEqual(700, tank.Repair());
			Assert.AreEqual(60, tank.Life);
			Assert.AreEqual(699, _red.Money);
		}

		[TestMethod]
		[DataRow(0)]
		[DataRow(699)]
		public void Repair_WhenTheMoneyIsShortForTenLife_DoesNothing(int money)
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			tank.Life = 50;
			_red.Money = money;

			Assert.AreEqual(0, tank.Repair());
			Assert.AreEqual(50, tank.Life);
			Assert.AreEqual(money, _red.Money);
		}

		[TestMethod]
		public void Repair_NearlyFullLife_HealsUpToFullAndPaysOnlyForThat()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			tank.Life = 95;
			_red.Money = 350;

			Assert.AreEqual(350, tank.Repair());
			Assert.AreEqual(100, tank.Life);
			Assert.AreEqual(0, _red.Money);
		}

		[TestMethod]
		public void Repair_AtFullLife_IsFree()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			_red.Money = 1000;

			Assert.AreEqual(0, tank.Repair());
			Assert.AreEqual(100, tank.Life);
			Assert.AreEqual(1000, _red.Money);
		}

		[TestMethod]
		public void Repair_CostsLifeAtTheRateMergingRefundsIt()
		{
			var merging = _board.AddUnit("Tank", _red, 0, 0);
			var merged = _board.AddUnit("Tank", _red, 1, 0);
			merging.Life = 70;
			merged.Life = 50; // 20 life over full
			var refund = merging.MergeInto(merged);
			merged.Life = 80;
			var money = _red.Money;

			Assert.AreEqual(refund, merged.Repair());
			Assert.AreEqual(money - refund, _red.Money);
		}

		[TestMethod]
		[DataRow("Infantry", "Factory", true)]
		[DataRow("Infantry", "City", true)]
		[DataRow("Tank", "Port", true)]
		[DataRow("Cruiser", "Port", true)]
		[DataRow("Cruiser", "City", false)]
		[DataRow("Fighter", "Airport", true)]
		[DataRow("Fighter", "Factory", false)]
		public void IsServicedBy_AnOwnBuildingOfItsType_OrAnyForFactoryUnits(string type, string building, bool expected)
		{
			var unit = _board.AddUnit(type, _red, 0, 0);

			Assert.AreEqual(expected, unit.IsServicedBy(_board.AddBuilding(Enum.Parse<BuildingType>(building), _red, 0, 0)));
		}

		[TestMethod]
		public void IsServicedBy_NotByEnemyOrNeutralBuildings_NorWithoutOne()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);

			Assert.IsFalse(unit.IsServicedBy(_board.AddBuilding(BuildingType.Factory, _blue, 0, 0)));
			Assert.IsFalse(unit.IsServicedBy(_board.AddBuilding(BuildingType.Factory, null, 0, 0)));
			Assert.IsFalse(unit.IsServicedBy(null));
		}

		[TestMethod]
		public void Resupply_FillsAmmoUpToTheStartingAmount()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var enemy = _board.AddUnit("Tank", _blue, 1, 0);
			tank.Attack(enemy, _board.Battlefield);
			Assert.AreEqual(5, tank.Ammo);

			tank.Resupply();

			Assert.AreEqual(6, tank.Ammo);
			Assert.AreEqual(tank.Definition.Gas, tank.Gas);
		}

		[TestMethod]
		public void Resupply_AWeaponWithoutAmmo_StaysWithout()
		{
			// Infantry's machine gun never runs out: its ammo is -1.
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);

			infantry.Resupply();

			Assert.AreEqual(-1, infantry.Ammo);
		}

		[TestMethod]
		public void Resupply_AMergedUnit_KeepsWhatItHasOverTheStartingAmounts()
		{
			var moving = _board.AddUnit("Tank", _red, 0, 0);
			var merged = _board.AddUnit("Tank", _red, 1, 0);
			merged.Life = 50;
			moving.MergeInto(merged);

			merged.Resupply();

			Assert.AreEqual(12, merged.Ammo);
			Assert.AreEqual(merged.Definition.Gas * 2, merged.Gas);
		}

		[TestMethod]
		public void InRange_UsesTheManhattanDistance()
		{
			var artillery = _board.AddUnit("Artillery", _red, 0, 0);

			Assert.IsFalse(artillery.InRange(_board.AddUnit("Infantry", _blue, 1, 0)));
			Assert.IsTrue(artillery.InRange(_board.AddUnit("Infantry", _blue, 1, 1)));
			Assert.IsTrue(artillery.InRange(_board.AddUnit("Infantry", _blue, 3, 0)));
			Assert.IsFalse(artillery.InRange(_board.AddUnit("Infantry", _blue, 2, 2)));
		}

		[TestMethod]
		public void InExtandedRange_ReturnsWhereADirectUnitCanAttackFrom()
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			var near = _board.AddUnit("Infantry", _blue, 3, 0);
			var far = _board.AddUnit("Infantry", _blue, 7, 7);

			var from = infantry.InExtandedRange(near, _board.Battlefield);

			Assert.IsTrue(from.HasValue);
			Assert.AreEqual(1f, Math.Abs(from.Value.X - 3) + Math.Abs(from.Value.Y - 0));
			Assert.IsNull(infantry.InExtandedRange(far, _board.Battlefield));
		}

		[TestMethod]
		public void InExtandedRange_IndirectUnitsOnlyFireFromWhereTheyAre()
		{
			var artillery = _board.AddUnit("Artillery", _red, 0, 0);
			var inRange = _board.AddUnit("Infantry", _blue, 2, 0);
			var outOfRange = _board.AddUnit("Infantry", _blue, 5, 0);

			Assert.AreEqual(Point.Zero, artillery.InExtandedRange(inRange, _board.Battlefield));
			Assert.IsNull(artillery.InExtandedRange(outOfRange, _board.Battlefield));
		}

		[TestMethod]
		public void InExtandedRange_CantGetPastAnEnemy()
		{
			var board = new Board(6, 1, _red, _blue);
			var infantry = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Infantry", _blue, 1, 0);
			var target = board.AddUnit("Infantry", _blue, 3, 0);

			Assert.IsNull(infantry.InExtandedRange(target, board.Battlefield), "(2, 0) is behind the enemy at (1, 0)");
		}

		[TestMethod]
		public void InExtandedRange_DoesntStopOnAFriend()
		{
			var board = new Board(6, 1, _red, _blue);
			var infantry = board.AddUnit("Infantry", _red, 0, 0);
			var friend = board.AddUnit("Tank", _red, 2, 0);
			var target = board.AddUnit("Infantry", _blue, 3, 0);

			Assert.IsNull(infantry.InExtandedRange(target, board.Battlefield), "the only tile next to the target is taken");

			friend.Moved = true;
			Assert.IsNull(infantry.InExtandedRange(target, board.Battlefield), "whether or not the friend has moved (#110)");
		}

		[TestMethod]
		public void InExtandedRange_PicksTheFirstTileRowByRow()
		{
			var infantry = _board.AddUnit("Infantry", _red, 3, 3);
			var target = _board.AddUnit("Infantry", _blue, 5, 3);

			Assert.AreEqual(new Point(5, 2), infantry.InExtandedRange(target, _board.Battlefield));
		}
	}
}
