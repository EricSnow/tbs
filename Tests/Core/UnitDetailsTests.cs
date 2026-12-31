using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>What the information box says about a unit (#33), in English.</summary>
	[TestClass]
	public class UnitDetailsTests
	{
		private Player _red;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_board = new Board(9, 9, _red, new Player(2, 2));
		}

		[TestMethod]
		[DataRow(100, 10)]
		[DataRow(91, 10)]
		[DataRow(90, 9)]
		[DataRow(1, 1)]
		public void ShownLife_IsTenthsRoundedUp(int life, int shown)
		{
			var unit = _board.AddUnit("Tank", _red, 0, 0);
			unit.Life = life;

			Assert.AreEqual(shown, unit.ShownLife);
		}

		[TestMethod]
		public void Lines_ANewTank()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);

			CollectionAssert.AreEqual(
				new[] { "Life 10/10", $"Move {tank.MovingDistance}, gas {tank.Gas}/{tank.Gas}", $"Tank gun ({tank.Ammo}), Machine gun", "Range 1" },
				(System.Collections.ICollection)UnitDetails.Lines(tank));
		}

		[TestMethod]
		public void Lines_ADamagedDefendingUnit()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			tank.Life = 42;
			tank.Defend();

			Assert.AreEqual("Life 5/10, defending: 10% less damage", UnitDetails.Lines(tank)[0]);
		}

		[TestMethod]
		public void Lines_AVeteran_ShowsItsRank_DefendingOrNot()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			tank.Life = 42;
			tank.Restore(tank.Life, tank.Ammo, tank.Gas, false, false, 2);

			Assert.AreEqual("Life 5/10, rank 2", UnitDetails.Lines(tank)[0]);
			tank.Defend();
			Assert.AreEqual("Life 5/10, rank 2, defending: 10% less damage", UnitDetails.Lines(tank)[0]);
		}

		[TestMethod]
		public void Lines_ATankThatMoved_ShowsTheGasLeftOutOfAFullTank()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var full = tank.Gas;
			tank.Move(new Point(3, 0), 3);

			Assert.AreEqual($"Move {tank.MovingDistance}, gas {full - 3}/{full}", UnitDetails.Lines(tank)[1]);
		}

		[TestMethod]
		public void Lines_AnIndirectUnit_ShowsItsRangeSpan()
		{
			var artillery = _board.AddUnit("Artillery", _red, 0, 0);

			Assert.AreEqual($"Range {artillery.RangeMin}–{artillery.RangeMax}", UnitDetails.Lines(artillery)[3]);
		}

		[TestMethod]
		public void Lines_AWeaponThatNeverRunsOut_HasNoAmmoCount()
		{
			Assert.AreEqual("Machine gun", UnitDetails.Lines(_board.AddUnit("Infantry", _red, 0, 0))[2]);
		}

		[TestMethod]
		public void Lines_AnUnarmedUnit_NoWeaponsAndNoRange()
		{
			var lines = UnitDetails.Lines(_board.AddUnit("Transport Copter", _red, 0, 0));

			Assert.AreEqual(3, lines.Count);
			Assert.AreEqual("No weapons", lines[2]);
		}

		[TestMethod]
		public void Lines_EveryUnit_HasNamedWeapons()
		{
			// Every weapon in Units.json has a translated name, not its code name.
			foreach (var type in _board.Catalog.Types)
			{
				var line = UnitDetails.Lines(_board.AddUnit(type, _red, 0, 0))[2];
				foreach (var codeName in new[] { "MachineGun", "TankGun", "AntiAir", "AirToGround", "HeavyTankGun", "MegaGun", "VulcanCannon", "CruiseMissile", "AntiShip" })
					Assert.IsFalse(line.Contains(codeName), $"{type}: {line}");
			}
		}
	}
}
