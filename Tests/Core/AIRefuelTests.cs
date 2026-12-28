using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// The AI refuels its aircraft (#151) when another turn away could leave them without the
	/// gas to get back. The Battle Copter here moves 6 and uses 2 gas a day, 1 a tile.
	/// </summary>
	[TestClass]
	public class AIRefuelTests
	{
		private Player _human;
		private PlayerAI _ai;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_human = new Player(1, 1);
			_ai = new PlayerAI(2, 2);
			_board = new Board(20, 3, _human, _ai);
		}

		private Unit Copter(int x, int gas)
		{
			var copter = _board.AddUnit("Battle Copter", _ai, x, 1);
			copter.Restore(copter.Life, copter.Ammo, gas, false, false);
			return copter;
		}

		/// <summary>An enemy next to the copter's tile, which it would attack.</summary>
		private Unit EnemyNextTo(Unit unit) =>
			_board.AddUnit("Infantry", _human, unit.Position.X + 1, unit.Position.Y);

		private void Think() => _ai.Think(_board.Battlefield, _board.Catalog);

		[TestMethod]
		public void AnAircraftLowOnGas_FliesToAnAirport_InsteadOfAttacking()
		{
			var airport = _board.AddBuilding(BuildingType.Airport, _ai, 1, 1);
			var copter = Copter(6, 8);
			var enemy = EnemyNextTo(copter);

			Think();

			Assert.AreEqual(airport.Position, copter.Position);
			Assert.AreEqual(3, copter.Gas);
			Assert.AreEqual(100, enemy.Life);
		}

		[TestMethod]
		public void AnAircraftWithPlentyOfGas_Attacks()
		{
			_board.AddBuilding(BuildingType.Airport, _ai, 1, 1);
			var copter = Copter(6, 99);
			var enemy = EnemyNextTo(copter);

			Think();

			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void AnAircraftWithJustEnoughGasToWaitATurn_Attacks()
		{
			// After a full move and a day's gas, 13 - 6 - 2 = 5 is still enough for the 5 tiles home.
			_board.AddBuilding(BuildingType.Airport, _ai, 1, 1);
			var copter = Copter(6, 13);
			var enemy = EnemyNextTo(copter);

			Think();

			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void AnAircraftWithNoAirport_KeepsFighting()
		{
			var copter = Copter(6, 3);
			var enemy = EnemyNextTo(copter);

			Think();

			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void AnAircraftWithTooLittleGasForAnyAirport_KeepsFighting()
		{
			_board.AddBuilding(BuildingType.Airport, _ai, 1, 1);
			var copter = Copter(6, 4);
			var enemy = EnemyNextTo(copter);

			Think();

			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void AnEnemyAirport_DoesntCount()
		{
			_board.AddBuilding(BuildingType.Airport, _human, 1, 1);
			var copter = Copter(6, 8);
			var enemy = EnemyNextTo(copter);

			Think();

			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void AnAirportBeyondThisTurnsReach_IsHeadedFor()
		{
			_board.AddBuilding(BuildingType.Airport, _ai, 1, 1);
			var copter = Copter(17, 20);

			Think();

			Assert.AreEqual(new Point(11, 1), copter.Position);
			Assert.AreEqual(14, copter.Gas);
		}

		[TestMethod]
		public void AnAircraftLowOnGasOnAnAirport_WaitsThereToRefuel()
		{
			_board.AddBuilding(BuildingType.Airport, _ai, 6, 1);
			var copter = Copter(6, 5);
			var enemy = EnemyNextTo(copter);

			Think();

			Assert.AreEqual(new Point(6, 1), copter.Position);
			Assert.AreEqual(100, enemy.Life);
		}

		[TestMethod]
		public void ALandUnit_NeverHeadsForABuildingToRefuel()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 1);
			var tank = _board.AddUnit("Tank", _ai, 6, 1);
			tank.Restore(tank.Life, tank.Ammo, 3, false, false);
			var enemy = EnemyNextTo(tank);

			Think();

			Assert.IsTrue(enemy.Life < 100);
		}
	}
}
