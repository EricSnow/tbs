using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Veteran units (#210): a rank for each enemy destroyed, up to the highest in Ranks.json.</summary>
	[TestClass]
	public class VeteranTests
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

		/// <summary>An infantry that any tank destroys in one shot.</summary>
		private Unit Weak(Player player, int x, int y)
		{
			var infantry = _board.AddUnit("Infantry", player, x, y);
			infantry.Life = 10;
			return infantry;
		}

		[TestMethod]
		public void ANewUnit_HasRankZero()
		{
			Assert.AreEqual(0, _board.AddUnit("Tank", _red, 0, 0).Rank);
		}

		[TestMethod]
		public void Attack_ThatDestroysTheTarget_GivesTheAttackerARank()
		{
			var tank = _board.AddUnit("Tank", _red, 4, 4);
			var target = Weak(_blue, 5, 4);

			tank.Attack(target, _board.Battlefield);

			CollectionAssert.DoesNotContain(_blue.Units, target);
			Assert.AreEqual(1, tank.Rank);
		}

		[TestMethod]
		public void Attack_ThatOnlyDamages_GivesNoRank()
		{
			var tank = _board.AddUnit("Tank", _red, 4, 4);
			var enemy = _board.AddUnit("Tank", _blue, 5, 4);

			tank.Attack(enemy, _board.Battlefield);

			Assert.IsTrue(enemy.Life > 0 && tank.Life > 0);
			Assert.AreEqual(0, tank.Rank);
			Assert.AreEqual(0, enemy.Rank);
		}

		[TestMethod]
		public void ACounterattack_ThatDestroysTheAttacker_GivesTheTargetARank()
		{
			var attacker = Weak(_red, 4, 4);
			var tank = _board.AddUnit("Tank", _blue, 5, 4);

			attacker.Attack(tank, _board.Battlefield);

			CollectionAssert.DoesNotContain(_red.Units, attacker);
			Assert.AreEqual(1, tank.Rank);
		}

		[TestMethod]
		public void ADefendingUnit_ThatDestroysTheAttackerFirst_GainsARank()
		{
			var attacker = Weak(_red, 4, 4);
			var tank = _board.AddUnit("Tank", _blue, 5, 4);
			tank.Defend();

			attacker.Attack(tank, _board.Battlefield);

			CollectionAssert.DoesNotContain(_red.Units, attacker);
			Assert.AreEqual(100, tank.Life, "fired first (#51)");
			Assert.AreEqual(1, tank.Rank);
		}

		[TestMethod]
		public void EachEnemyDestroyed_GivesARank_UpToTheHighest()
		{
			var tank = _board.AddUnit("Tank", _red, 4, 4);

			for (var expected = 1; expected <= 4; ++expected)
			{
				tank.Attack(Weak(_blue, 5, 4), _board.Battlefield);
				Assert.AreEqual(Math.Min(expected, 3), tank.Rank);
			}
		}

		[TestMethod]
		public void WithRanksOff_NoUnitGainsOne()
		{
			_board = new Board(9, 9, _red, _blue) { Catalog = TestData.CatalogWithRanks("{ \"ranks\": [] }") };
			var tank = _board.AddUnit("Tank", _red, 4, 4);

			tank.Attack(Weak(_blue, 5, 4), _board.Battlefield);

			Assert.AreEqual(0, tank.Rank);
		}

		[TestMethod]
		public void ACruiseMissile_ThatDestroysItsTarget_IsGoneWithoutARank()
		{
			var missile = _board.AddUnit("Cruise Missile", _red, 4, 4);
			var target = Weak(_blue, 5, 4);

			missile.Attack(target, _board.Battlefield);

			CollectionAssert.DoesNotContain(_blue.Units, target);
			CollectionAssert.DoesNotContain(_red.Units, missile);
			Assert.AreEqual(0, missile.Rank);
		}

		[TestMethod]
		public void DestroyingACruiseMissile_GivesARank()
		{
			var missile = _board.AddUnit("Cruise Missile", _blue, 4, 4);
			var tank = _board.AddUnit("Tank", _red, 5, 4);

			tank.Attack(missile, _board.Battlefield);

			Assert.AreEqual(1, tank.Rank, "it is an enemy unit destroyed");
		}

		[TestMethod]
		[DataRow(2, 0, DisplayName = "The merging unit's")]
		[DataRow(0, 2, DisplayName = "The merged unit's")]
		[DataRow(1, 3, DisplayName = "Both ranked")]
		public void Merging_KeepsTheHigherRank(int mergingRank, int mergedRank)
		{
			var merging = _board.AddUnit("Tank", _red, 0, 0);
			var merged = _board.AddUnit("Tank", _red, 1, 0);
			merging.Restore(50, merging.Ammo, merging.Gas, false, false, mergingRank);
			merged.Restore(50, merged.Ammo, merged.Gas, false, false, mergedRank);

			merging.MergeInto(merged);

			Assert.AreEqual(Math.Max(mergingRank, mergedRank), merged.Rank);
		}

		[TestMethod]
		public void Restore_SetsTheRank_WithinTheCataloguesRanks()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);

			tank.Restore(100, tank.Ammo, tank.Gas, false, false, 3);
			Assert.AreEqual(3, tank.Rank);

			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => tank.Restore(100, tank.Ammo, tank.Gas, false, false, 4));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => tank.Restore(100, tank.Ammo, tank.Gas, false, false, -1));
			Assert.AreEqual(3, tank.Rank, "unchanged");
		}

		// ----- The bonuses

		/// <summary>A tank of a rank on a road, which gives no defence stars (#85).</summary>
		private Unit Tank(Player player, int x, int y, int rank)
		{
			var tank = _board.AddUnit("Tank", player, x, y);
			_board.Set(x, y, "Road");
			tank.Restore(100, tank.Ammo, tank.Gas, false, false, rank);
			return tank;
		}

		[TestMethod]
		[DataRow(0, 55, DisplayName = "Rank 0: the damage chart's 55")]
		[DataRow(1, 57, DisplayName = "Rank 1: 5% more")]
		[DataRow(2, 60, DisplayName = "Rank 2: 10% more")]
		[DataRow(3, 66, DisplayName = "Rank 3: 20% more")]
		public void ARankedAttacker_DoesMoreDamage(int rank, int expected)
		{
			var attacker = Tank(_red, 4, 4, rank);
			var target = Tank(_blue, 5, 4, 0);

			Assert.AreEqual(expected, attacker.Damage(target, _board.Battlefield));
		}

		[TestMethod]
		[DataRow(1, 52, DisplayName = "Rank 1: 5% less")]
		[DataRow(2, 49, DisplayName = "Rank 2: 10% less")]
		[DataRow(3, 46, DisplayName = "Rank 3: 15% less")]
		public void ARankedTarget_TakesLessDamage(int rank, int expected)
		{
			var attacker = Tank(_red, 4, 4, 0);
			var target = Tank(_blue, 5, 4, rank);

			Assert.AreEqual(expected, attacker.Damage(target, _board.Battlefield));
		}

		[TestMethod]
		public void BothBonuses_AndDefending_AllApply()
		{
			var attacker = Tank(_red, 4, 4, 3);
			var target = Tank(_blue, 5, 4, 2);
			target.Defend();

			Assert.AreEqual((int)(55 * 1.2 * 0.9 * Unit.DefendingDamage), attacker.Damage(target, _board.Battlefield));
		}

		[TestMethod]
		public void TheBonuses_ComeFromRanksJson()
		{
			_board = new Board(9, 9, _red, _blue) { Catalog = TestData.CatalogWithRanks("{ \"ranks\": [ { \"attack\": 100, \"defense\": 50 } ] }") };
			var veteran = Tank(_red, 4, 4, 1);
			var rookie = Tank(_blue, 5, 4, 0);

			Assert.AreEqual(110, veteran.Damage(rookie, _board.Battlefield), "twice the damage chart's 55");
			Assert.AreEqual(27, rookie.Damage(veteran, _board.Battlefield), "half of 55, rounded down");
		}

		[TestMethod]
		[DataRow(0, 0)]
		[DataRow(3, 0)]
		[DataRow(0, 3)]
		[DataRow(2, 1)]
		public void TheForecast_MatchesTheAttack(int attackerRank, int targetRank)
		{
			var attacker = Tank(_red, 4, 4, attackerRank);
			var target = Tank(_blue, 5, 4, targetRank);
			var forecast = attacker.Forecast(target, attacker.Position, _board.Battlefield);

			attacker.Attack(target, _board.Battlefield);

			Assert.AreEqual(100 - forecast.Dealt, target.Life);
			Assert.AreEqual(100 - forecast.Taken, attacker.Life);
		}

		[TestMethod]
		public void TheCounterattack_UsesTheRanksToo()
		{
			var attacker = Tank(_red, 4, 4, 0);
			var target = Tank(_blue, 5, 4, 3);
			var rookieTarget = Tank(_blue, 0, 0, 0);
			var rookieAttacker = Tank(_red, 1, 0, 0);

			attacker.Attack(target, _board.Battlefield);
			rookieAttacker.Attack(rookieTarget, _board.Battlefield);

			Assert.IsTrue(target.Life > rookieTarget.Life, "the veteran took less");
			Assert.IsTrue(attacker.Life < rookieAttacker.Life, "and hit back harder");
		}
	}
}
