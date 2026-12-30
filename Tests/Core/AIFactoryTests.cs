using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// An AI unit with nothing to do keeps its player's production buildings free, so the AI
	/// can still buy units there (#202, #177). Each test plays one unit, so nothing is bought.
	/// The Tank here moves 6, 1 a tile on plains.
	/// </summary>
	[TestClass]
	public class AIFactoryTests
	{
		private Player _human;
		private PlayerAI _ai;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_human = new Player(1, 1);
			_ai = new PlayerAI(2, 2);
			_board = new Board(11, 3, _human, _ai);
		}

		private void PlayNextUnit() => _ai.PlayNextUnit(_board.Battlefield, _board.Catalog);

		// ----- Staying put

		[TestMethod]
		[DataRow(BuildingType.Factory)]
		[DataRow(BuildingType.Port)]
		[DataRow(BuildingType.Airport)]
		public void AUnitWithNothingToDo_OnItsOwnProductionBuilding_StepsAside(BuildingType type)
		{
			_board.AddBuilding(type, _ai, 5, 1);
			var tank = _board.AddUnit("Tank", _ai, 5, 1);

			PlayNextUnit();

			Assert.AreEqual(new Point(5, 0), tank.Position, "the nearest tile, the top row first");
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		public void AUnitWithNothingToDo_StepsAside_NotOntoAnotherOfItsProductionBuildings()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 5, 1);
			_board.AddBuilding(BuildingType.Airport, _ai, 5, 0);
			var tank = _board.AddUnit("Tank", _ai, 5, 1);

			PlayNextUnit();

			Assert.AreEqual(new Point(4, 1), tank.Position);
		}

		[TestMethod]
		public void AUnitWithNothingToDo_OnItsOwnFactory_StaysWhenItCantMove()
		{
			_board = new Board(1, 1, _human, _ai);
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			var tank = _board.AddUnit("Tank", _ai, 0, 0);

			PlayNextUnit();

			Assert.AreEqual(Point.Zero, tank.Position);
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		public void AUnitWithNothingToDo_OnItsOwnFactory_StaysWhenEveryOtherTileInReachIsAProductionBuilding()
		{
			_board = new Board(2, 1, _human, _ai);
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 0);
			var tank = _board.AddUnit("Tank", _ai, 0, 0);

			PlayNextUnit();

			Assert.AreEqual(Point.Zero, tank.Position);
		}

		[TestMethod]
		public void AUnitWithNothingToDo_OnACity_Stays()
		{
			_board.AddBuilding(BuildingType.City, _ai, 5, 1);
			var tank = _board.AddUnit("Tank", _ai, 5, 1);

			PlayNextUnit();

			Assert.AreEqual(new Point(5, 1), tank.Position);
		}

		[TestMethod]
		public void AUnitWithNothingToDo_OnAnotherPlayersFactory_Stays()
		{
			// The Tank can't capture, and it is not this AI's factory to keep free.
			_board.AddBuilding(BuildingType.Factory, _human, 5, 1);
			var tank = _board.AddUnit("Tank", _ai, 5, 1);

			PlayNextUnit();

			Assert.AreEqual(new Point(5, 1), tank.Position);
		}

		[TestMethod]
		public void ADamagedUnit_OnItsOwnFactory_StaysToBeRepaired()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 5, 1);
			var tank = _board.AddUnit("Tank", _ai, 5, 1);
			tank.Restore(50, tank.Ammo, tank.Gas, false, false);

			PlayNextUnit();

			Assert.AreEqual(new Point(5, 1), tank.Position);
			Assert.IsTrue(tank.Defending);
		}

		// ----- Advancing on the enemy headquarters

		/// <summary>A one-row board with the enemy headquarters at its far end, out of the Tank's reach.</summary>
		private Unit TankAdvancingPast(BuildingType building)
		{
			_board = new Board(11, 1, _human, _ai);
			_board.AddBuilding(BuildingType.Headquarter, _human, 10, 0);
			_board.AddBuilding(building, _ai, 6, 0);
			return _board.AddUnit("Tank", _ai, 0, 0);
		}

		[TestMethod]
		public void AnAdvancingUnit_StopsShortOfItsOwnFactory()
		{
			var tank = TankAdvancingPast(BuildingType.Factory);

			PlayNextUnit();

			Assert.AreEqual(new Point(5, 0), tank.Position);
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		public void AnAdvancingUnit_StopsOnItsOwnCity()
		{
			var tank = TankAdvancingPast(BuildingType.City);

			PlayNextUnit();

			Assert.AreEqual(new Point(6, 0), tank.Position);
		}
	}
}
