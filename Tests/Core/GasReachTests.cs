using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// A unit low on gas reaches less (#151): its move range, attack range and path preview
	/// shrink, and the AI moves it only as far as its gas allows. The Tank here moves 6, the
	/// Infantry 3, on plains that cost them 1 a tile.
	/// </summary>
	[TestClass]
	public class GasReachTests
	{
		private Player _red;
		private PlayerAI _ai;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_ai = new PlayerAI(2, 2);
			_board = new Board(9, 3, _red, _ai);
		}

		private Unit Add(string type, Player player, int x, int y, int gas)
		{
			var unit = _board.AddUnit(type, player, x, y);
			unit.Restore(unit.Life, unit.Ammo, gas, false, false);
			return unit;
		}

		private GameSession Select(Unit unit)
		{
			var session = _board.Session();
			session.Select(unit);
			return session;
		}

		// ----- What the player sees

		[TestMethod]
		[DataRow(70, 6, DisplayName = "Plenty of gas")]
		[DataRow(2, 2, DisplayName = "2 gas")]
		[DataRow(0, 0, DisplayName = "No gas")]
		public void AvailableMoves_GoAsFarAsTheGas(int gas, int furthest)
		{
			var session = Select(Add("Tank", _red, 0, 1, gas));

			Assert.IsTrue(session.AvailableMoves[1, furthest], "its own tile, or as far as it can go");
			Assert.IsFalse(session.AvailableMoves[1, furthest + 1]);
		}

		[TestMethod]
		[DataRow(99, 4, DisplayName = "Plenty of gas: 3 moves and 1 to fire")]
		[DataRow(1, 2, DisplayName = "1 gas")]
		[DataRow(0, 1, DisplayName = "No gas: only next to it")]
		public void AvailableAttacks_ReachAsFarAsTheGasAndTheRange(int gas, int furthest)
		{
			var session = Select(Add("Infantry", _red, 0, 1, gas));

			Assert.AreEqual(1, session.AvailableAttacks[1, furthest]);
			Assert.AreEqual(0, session.AvailableAttacks[1, furthest + 1]);
		}

		[TestMethod]
		public void AnEnemyOutOfTheGasReach_IsNoTarget()
		{
			var infantry = Add("Infantry", _red, 0, 1, 1);
			var enemy = Add("Infantry", _ai, 3, 1, 99);
			var session = Select(infantry);

			Assert.AreEqual(1, session.AvailableAttacks[1, 2], "fired at from (1, 1)");
			Assert.AreNotEqual(2, session.AvailableAttacks[1, 3]);
			Assert.IsNull(session.MenuForSelectedUnit(enemy.Position));
		}

		[TestMethod]
		public void MovePath_StopsWhereTheGasRunsOut()
		{
			var session = Select(Add("Tank", _red, 0, 1, 2));

			session.UpdateMovePath(new Point(3, 1));
			Assert.IsNull(session.MovePath, "3 tiles is past the gas");

			session.UpdateMovePath(new Point(2, 1));
			Assert.AreEqual(new Point(2, 1), session.MovePath[^1].Position);
		}

		[TestMethod]
		public void MovePath_WithPlentyOfGas_GoesAsFarAsTheMovement()
		{
			var session = Select(Add("Tank", _red, 0, 1, 70));

			session.UpdateMovePath(new Point(6, 1));

			Assert.AreEqual(new Point(6, 1), session.MovePath[^1].Position);
		}

		// ----- The AI

		private void Think() => _ai.Think(_board.Battlefield, _board.Catalog);

		[TestMethod]
		public void TheAI_AdvancesOnlyAsFarAsTheGas()
		{
			_board.AddBuilding(BuildingType.Headquarter, _red, 8, 1);
			var tank = Add("Tank", _ai, 0, 1, 2);

			Think();

			Assert.AreEqual(2, tank.Position.X);
			Assert.AreEqual(0, tank.Gas);
		}

		[TestMethod]
		public void TheAI_DoesntCaptureABuildingPastTheGas()
		{
			var city = _board.AddBuilding(BuildingType.City, null, 2, 1);
			var infantry = Add("Infantry", _ai, 0, 1, 1);

			Think();

			Assert.AreEqual(new Point(1, 1), infantry.Position, "on its way");
			Assert.AreEqual(0, infantry.Gas);
			Assert.IsNull(city.Player);
		}

		[TestMethod]
		public void TheAI_WithNoGas_StaysPut_AndDoesntAttackWhatIsOutOfRange()
		{
			_board.AddBuilding(BuildingType.Headquarter, _red, 8, 1);
			var tank = Add("Tank", _ai, 0, 1, 0);
			var enemy = Add("Infantry", _red, 2, 1, 99);

			Think();

			Assert.AreEqual(new Point(0, 1), tank.Position);
			Assert.AreEqual(100, enemy.Life);
		}

		[TestMethod]
		public void TheAI_WithNoGas_StillAttacksANeighbour()
		{
			var tank = Add("Tank", _ai, 0, 1, 0);
			var enemy = Add("Infantry", _red, 1, 1, 99);

			Think();

			Assert.AreEqual(new Point(0, 1), tank.Position);
			Assert.IsTrue(enemy.Life < 100);
		}
	}
}
