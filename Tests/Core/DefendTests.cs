using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Defending (#51): 10% less damage, and firing first at attackers it can reach.</summary>
	[TestClass]
	public class DefendTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(9, 9, _red, _blue);
		}

		private Unit Defending(string type, Player player, int x, int y)
		{
			var unit = _board.AddUnit(type, player, x, y);
			unit.Defend();
			return unit;
		}

		[TestMethod]
		public void Damage_ToADefendingUnit_IsTenPercentLess()
		{
			var tank = _board.AddUnit("Tank", _red, 4, 4);
			var infantry = _board.AddUnit("Infantry", _blue, 5, 4);
			_board.Set(5, 4, "Road"); // no defence stars (#85)
			var normal = tank.Damage(infantry, _board.Terrains, _board.Buildings);

			infantry.Defend();

			Assert.AreEqual((int)(normal * Unit.DefendingDamage), tank.Damage(infantry, _board.Terrains, _board.Buildings));
			Assert.IsTrue(tank.Damage(infantry, _board.Terrains, _board.Buildings) < normal);
		}

		[TestMethod]
		public void Attack_TheDefenderFiresFirst_ThenTheAttackerHitsWithWhatsLeft()
		{
			var attacker = _board.AddUnit("Tank", _red, 4, 4);
			var defender = Defending("Tank", _blue, 5, 4);
			var firstShot = defender.Damage(attacker, _board.Terrains, _board.Buildings);

			// The same shot from a tank already hit by the defender.
			var twin = _board.AddUnit("Tank", _red, 0, 0);
			twin.Life = 100 - firstShot;
			var twinTarget = Defending("Tank", _blue, 1, 0);
			var secondShot = twin.Damage(twinTarget, _board.Terrains, _board.Buildings);

			attacker.Attack(defender, _board.Terrains, _board.Buildings);

			Assert.AreEqual(100 - firstShot, attacker.Life, "hit once, first, at full strength");
			Assert.AreEqual(100 - secondShot, defender.Life, "hit once, by the weakened attacker, 10% less");
		}

		[TestMethod]
		public void Attack_AnAttackerDestroyedFirst_DoesNoDamage()
		{
			var attacker = _board.AddUnit("Infantry", _red, 4, 4);
			attacker.Life = 10;
			var defender = Defending("Tank", _blue, 5, 4);

			attacker.Attack(defender, _board.Terrains, _board.Buildings);

			Assert.IsTrue(attacker.Life <= 0);
			CollectionAssert.DoesNotContain(_red.Units, attacker);
			Assert.AreEqual(100, defender.Life);
		}

		[TestMethod]
		public void Attack_FromOutOfTheDefendersReach_NoFirstShotAndNoCounter()
		{
			var artillery = _board.AddUnit("Artillery", _red, 2, 4);
			var defender = Defending("Tank", _blue, 4, 4);
			var expected = artillery.Damage(defender, _board.Terrains, _board.Buildings);

			artillery.Attack(defender, _board.Terrains, _board.Buildings);

			Assert.AreEqual(100, artillery.Life);
			Assert.AreEqual(100 - expected, defender.Life);
		}

		[TestMethod]
		public void Attack_OnAUnitNotDefending_IsAsBefore_AttackerFirstThenCounter()
		{
			var attacker = _board.AddUnit("Tank", _red, 4, 4);
			var defender = _board.AddUnit("Tank", _blue, 5, 4);
			var firstShot = attacker.Damage(defender, _board.Terrains, _board.Buildings);

			attacker.Attack(defender, _board.Terrains, _board.Buildings);

			Assert.AreEqual(100 - firstShot, defender.Life);
			Assert.IsTrue(attacker.Life < 100, "countered");
		}

		[TestMethod]
		public void Attack_ByADefendingUnit_DoesntFireFirstForTheAttacker()
		{
			// Defending only helps the unit being attacked.
			var attacker = Defending("Tank", _red, 4, 4);
			var defender = _board.AddUnit("Tank", _blue, 5, 4);
			var firstShot = attacker.Damage(defender, _board.Terrains, _board.Buildings);

			attacker.Attack(defender, _board.Terrains, _board.Buildings);

			Assert.AreEqual(100 - firstShot, defender.Life);
		}

		[TestMethod]
		public void Attack_ACruiseMissileOnADefender_IsShotDownFirst()
		{
			var missile = _board.AddUnit("Cruise Missile", _red, 4, 4);
			var defender = Defending("Infantry", _blue, 5, 4);

			missile.Attack(defender, _board.Terrains, _board.Buildings);

			Assert.AreEqual(100, defender.Life);
			CollectionAssert.DoesNotContain(_red.Units, missile);
		}

		[TestMethod]
		public void Attack_ADefendingCruiseMissile_IsStillDestroyedWithoutFiring()
		{
			var tank = _board.AddUnit("Tank", _red, 4, 4);
			var missile = Defending("Cruise Missile", _blue, 5, 4);

			tank.Attack(missile, _board.Terrains, _board.Buildings);

			Assert.AreEqual(100, tank.Life);
			CollectionAssert.DoesNotContain(_blue.Units, missile);
		}

		[TestMethod]
		public void NextTurn_EndsDefendingForThatPlayersUnits()
		{
			var red = Defending("Tank", _red, 4, 4);
			var blue = Defending("Tank", _blue, 6, 4);

			_red.NextTurn();

			Assert.IsFalse(red.Defending);
			Assert.IsFalse(red.Moved);
			Assert.IsTrue(blue.Defending);
		}

		[TestMethod]
		public void UnitsStartNotDefending()
		{
			Assert.IsFalse(_board.AddUnit("Tank", _red, 4, 4).Defending);
		}
	}
}
