using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>The damage forecast (#94): what an attack would do, without doing it.</summary>
	[TestClass]
	public class AttackForecastTests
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

		private AttackForecast Forecast(Unit attacker, Unit target) =>
			attacker.Forecast(target, attacker.Position, _board.Battlefield);

		[TestMethod]
		[DataRow(100, 100, false, true, true, false, DisplayName = "Full life")]
		[DataRow(100, 100, true, true, true, false, DisplayName = "The target defends")]
		[DataRow(64, 35, false, true, true, false, DisplayName = "Both damaged")]
		[DataRow(35, 64, true, true, true, false, DisplayName = "Both damaged, the target defends")]
		[DataRow(3, 100, true, true, true, false, DisplayName = "The attacker may not survive to fire")]
		[DataRow(100, 100, true, false, true, false, DisplayName = "The attacker has no main weapon ammo")]
		[DataRow(100, 100, false, true, false, false, DisplayName = "The target has no main weapon ammo")]
		[DataRow(64, 100, true, true, false, false, DisplayName = "The defending target has no main weapon ammo")]
		[DataRow(100, 100, false, true, true, true, DisplayName = "Attacked from another tile")]
		[DataRow(64, 35, true, true, true, true, DisplayName = "Attacked from another tile, the target defends")]
		[DataRow(100, 100, true, false, false, true, DisplayName = "Attacked from another tile, neither has main weapon ammo")]
		public void Forecast_IsWhatTheAttackThenDoes_ForEveryPairOfUnits(int life, int targetLife, bool defending,
			bool attackerHasAmmo, bool targetHasAmmo, bool fromElsewhere)
		{
			_board.Set(0, 0, "Wood"); // 3 stars for the attacker; the target's plains give 1
			var from = new Point(0, 0);
			foreach (var type in _board.Catalog.Types)
				foreach (var targetType in _board.Catalog.Types)
					for (var distance = 1; distance <= 4; ++distance)
					{
						// Attacking from another tile: the forecast is made where the attacker
						// stands now, out of range on plains, and the attack from the wood.
						var attacker = Armed(_board.Catalog.Create(type, new Player(1, 1), fromElsewhere ? new Point(0, 8) : from),
							life, attackerHasAmmo, false);
						var target = Armed(_board.Catalog.Create(targetType, new Player(2, 2), new Point(distance, 0)),
							targetLife, targetHasAmmo, defending);

						var forecast = attacker.Forecast(target, from, _board.Battlefield);
						var name = $"{type} on {targetType}, {distance} away";
						Assert.AreEqual(life, attacker.Life, name + ": nothing happens yet");
						Assert.AreEqual(targetLife, target.Life, name + ": nothing happens yet");

						if (fromElsewhere)
							attacker = Armed(_board.Catalog.Create(type, attacker.Player, from), life, attackerHasAmmo, false);
						attacker.Attack(target, _board.Battlefield);

						Assert.AreEqual(targetLife - Math.Max(0, target.Life), forecast.Dealt, name + ": dealt");
						Assert.AreEqual(life - Math.Max(0, attacker.Life), forecast.Taken, name + ": taken");
					}
		}

		/// <summary>Sets a new unit's life, whether it has main weapon ammo left, and whether it defends.</summary>
		private static Unit Armed(Unit unit, int life, bool hasAmmo, bool defending)
		{
			unit.Restore(life, hasAmmo ? unit.Ammo : 0, unit.Gas, defending, defending);
			return unit;
		}

		[TestMethod]
		public void Forecast_CountsTheCounterattack_WithTheLifeTheTargetHasLeft()
		{
			var attacker = _board.AddUnit("Infantry", _red, 0, 0);
			var target = _board.AddUnit("Infantry", _blue, 1, 0);

			Assert.AreEqual(new AttackForecast(49, 29), Forecast(attacker, target), "55 × 0.9, then 55 × 0.6 × 0.9");
		}

		[TestMethod]
		public void Forecast_UsesTheTerrainOfTheTileAttackedFrom()
		{
			var attacker = _board.AddUnit("Infantry", _red, 0, 0);
			var target = _board.AddUnit("Infantry", _blue, 3, 0);
			_board.Set(2, 0, "Mountain");

			var forecast = attacker.Forecast(target, new Point(2, 0), _board.Battlefield);

			Assert.AreEqual(new AttackForecast(49, 19), forecast, "55 × 0.6 × 0.6 back");
			Assert.AreEqual(new Point(0, 0), attacker.Position, "it hasn't moved");
		}

		[TestMethod]
		public void Forecast_NeverMoreThanTheLifeLeft()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var infantry = _board.AddUnit("Infantry", _blue, 1, 0);
			infantry.Life = 10;

			Assert.AreEqual(new AttackForecast(10, 0), Forecast(tank, infantry), "destroyed, so it doesn't fire back");
		}

		[TestMethod]
		public void Forecast_WithoutAmmoOrASecondaryWeapon_OnlyTakesDamage()
		{
			var gunboat = _board.AddUnit("Gunboat", _red, 0, 0);
			var target = _board.AddUnit("Cruiser", _blue, 1, 0);
			gunboat.Attack(target, _board.Battlefield, false);
			Assert.AreEqual(0, gunboat.Ammo);

			var forecast = Forecast(gunboat, target);

			Assert.AreEqual(0, forecast.Dealt);
			Assert.IsTrue(forecast.Taken > 0);
		}

		[TestMethod]
		public void Forecast_OutOfRange_IsNothing()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var infantry = _board.AddUnit("Infantry", _blue, 5, 5);

			Assert.AreEqual(new AttackForecast(0, 0), Forecast(tank, infantry));
		}
	}
}
