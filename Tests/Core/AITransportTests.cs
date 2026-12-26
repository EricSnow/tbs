using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>The AI using transports (#47).</summary>
	[TestClass]
	public class AITransportTests
	{
		private Player _red;
		private PlayerAI _ai;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_ai = new PlayerAI(2, 2);
			_board = new Board(24, 5, _red, _ai);
			// Somewhere for red to be, so the game isn't over.
			_board.AddUnit("Infantry", _red, 23, 4);
		}

		private void Think() => _ai.Think(_board.Battlefield, _board.Catalog);

		private bool NeedsLift(Unit unit) => AITransport.NeedsLift(unit, _board.Battlefield);

		private Unit CarrierInReach(Unit unit) => AITransport.CarrierInReach(
			unit, new MovementRange(_board.Battlefield, unit, unit.MovingDistance), _board.Units);

		/// <summary>Makes whole columns of the board, from x to x, one terrain: Sea unless said otherwise.</summary>
		private void Columns(int fromX, int toX, string terrain = "Sea")
		{
			for (var x = fromX; x <= toX; ++x)
				for (var y = 0; y < 5; ++y)
					_board.Set(x, y, terrain);
		}

		/// <summary>Starts another AI turn: every unit can move again.</summary>
		private void NextTurn()
		{
			foreach (var unit in _board.Units.Concat(_board.Units.SelectMany(u => u.Cargo)).ToList())
				unit.Moved = false;
			Think();
		}

		// ----- Who wants a lift

		[TestMethod]
		public void NeedsLift_NothingToCaptureWithinTwoTurns_True()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, null, 7, 0);

			Assert.IsTrue(NeedsLift(infantry), "7 tiles: more than 2 × 3");
		}

		[TestMethod]
		public void NeedsLift_SomethingToCaptureWithinTwoTurns_False()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, null, 6, 0);
			_board.AddBuilding(BuildingType.City, null, 20, 0);

			Assert.IsFalse(NeedsLift(infantry));
		}

		[TestMethod]
		public void NeedsLift_AcrossWater_True()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			for (var y = 0; y < 5; ++y)
				_board.Set(2, y, "Sea");
			_board.AddBuilding(BuildingType.City, null, 4, 0);

			Assert.IsTrue(NeedsLift(infantry));
		}

		[TestMethod]
		public void NeedsLift_NothingLeftToCapture_False()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, _ai, 20, 0);

			Assert.IsFalse(NeedsLift(infantry));
		}

		[TestMethod]
		public void NeedsLift_UnitsThatDontCapture_OrStandOnABuildingToCapture_OrAboard_False()
		{
			var city = _board.AddBuilding(BuildingType.City, null, 20, 0);
			var tank = _board.AddUnit("Tank", _ai, 0, 0);
			// Standing on a building it neutralized: something to capture right here.
			var neutralizing = _board.AddUnit("Infantry", _ai, 0, 1);
			_board.AddBuilding(BuildingType.City, _red, 0, 1);
			var rig = _board.AddUnit("Rig", _ai, 0, 2);
			var aboard = _board.AddUnit("Infantry", _ai, 0, 2);
			AITransport.Board(aboard, rig, _board.Units);

			Assert.IsFalse(NeedsLift(tank));
			Assert.IsFalse(NeedsLift(neutralizing));
			Assert.IsFalse(NeedsLift(aboard));
			Assert.IsNotNull(city);
		}

		// ----- Boarding

		[TestMethod]
		public void CarrierInReach_FindsTheNearestOwnCarrierWithRoom()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Rig", _ai, 3, 0);
			var near = _board.AddUnit("Rig", _ai, 1, 1);
			_board.AddUnit("Rig", _red, 1, 0);

			Assert.AreSame(near, CarrierInReach(infantry));
		}

		[TestMethod]
		public void CarrierInReach_TooFarOrFull_Null()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Rig", _ai, 4, 0);
			var full = _board.AddUnit("Recon", _ai, 1, 0);
			AITransport.Board(_board.AddUnit("Mech", _ai, 1, 0), full, _board.Units);

			Assert.IsNull(CarrierInReach(infantry));
		}

		[TestMethod]
		public void Think_AUnitFarFromAnythingToCapture_BoardsACarrierInReach()
		{
			_board.AddBuilding(BuildingType.City, null, 20, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			var rig = _board.AddUnit("Rig", _ai, 1, 0);

			Think();

			Assert.AreSame(rig, infantry.Carrier);
			CollectionAssert.DoesNotContain(_board.Units, infantry);
		}

		[TestMethod]
		public void Think_AUnitNearSomethingToCapture_WalksInstead()
		{
			_board.AddBuilding(BuildingType.City, null, 3, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Rig", _ai, 0, 1);

			Think();

			Assert.IsNull(infantry.Carrier);
			Assert.AreEqual(new Point(3, 0), infantry.Position);
		}

		// ----- Carrying and dropping

		[TestMethod]
		public void Think_ALoadedCarrierFarAway_HeadsForTheBuildingAndKeepsItsPassenger()
		{
			_board.AddBuilding(BuildingType.City, null, 20, 0);
			var rig = _board.AddUnit("Rig", _ai, 0, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			AITransport.Board(infantry, rig, _board.Units);
			infantry.Moved = false;

			Think();

			Assert.AreEqual(6, TileDistance.Around(rig.Position, Point.Zero), "a full move towards the city");
			Assert.IsTrue(rig.Position.X > 0);
			Assert.AreSame(rig, infantry.Carrier);
			Assert.AreEqual(rig.Position, infantry.Position);
			Assert.IsTrue(rig.Defending);
		}

		[TestMethod]
		public void Think_ALoadedCarrierCloseEnough_DropsItsPassengersNearTheBuilding()
		{
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			var rig = _board.AddUnit("Rig", _ai, 0, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			var mech = _board.AddUnit("Mech", _ai, 0, 0);
			AITransport.Board(infantry, rig, _board.Units);
			AITransport.Board(mech, rig, _board.Units);
			infantry.Moved = false;
			mech.Moved = false;

			Think();

			Assert.IsTrue(TileDistance.Around(rig.Position, new Point(9, 0)) <= Unit.DropDistance + 1);
			Assert.AreEqual(0, rig.Cargo.Count);
			CollectionAssert.IsSubsetOf(new[] { infantry, mech }, _board.Units);
			Assert.IsTrue(infantry.Moved && mech.Moved, "dropped units are done for the turn");
			Assert.IsTrue(TileDistance.Around(infantry.Position, rig.Position) <= Unit.DropDistance);
		}

		[TestMethod]
		public void Think_AnEmptyCarrier_GoesToFetchAUnitWaitingForALift()
		{
			_board.AddBuilding(BuildingType.City, null, 20, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			infantry.Moved = true;
			var rig = _board.AddUnit("Rig", _ai, 12, 4);

			Think();

			Assert.IsTrue(TileDistance.Around(rig.Position, infantry.Position) < 12);
			Assert.IsTrue(rig.Defending);
		}

		// ----- Buying a carrier

		[TestMethod]
		public void Think_UnitsWaitingAndNoCarrier_BuysTheCheapestCarrierForThem()
		{
			_board.AddBuilding(BuildingType.City, null, 20, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 2, 4);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			infantry.Moved = true;
			_ai.Money = 4000;

			Think();

			var bought = _ai.Units.Single(u => u.Position == new Point(2, 4));
			Assert.AreEqual("Recon", bought.Type, "4,000: the cheapest Factory unit that carries Infantry");
			Assert.AreEqual(0, _ai.Money);
			CollectionAssert.Contains(_board.Units, bought);
			Assert.IsTrue(_ai.BoughtCaptureUnitRecently, "a Recon can capture (#50)");
		}

		[TestMethod]
		public void BuyCarrier_NotEnoughMoney_Null()
		{
			_board.AddBuilding(BuildingType.City, null, 20, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 2, 4);
			_board.AddUnit("Infantry", _ai, 0, 0);
			_ai.Money = 3999;

			Assert.IsNull(AITransport.BuyCarrier(_ai, _board.Battlefield, _board.Catalog));
		}

		[TestMethod]
		public void BuyCarrier_PaysTheCataloguesPrice()
		{
			var board = new Board(24, 5, _red, _ai) { Catalog = TestData.CatalogWithPrice("Rig", 3000) };
			board.AddBuilding(BuildingType.City, null, 20, 0);
			board.AddBuilding(BuildingType.Factory, _ai, 2, 4);
			board.AddUnit("Infantry", _ai, 0, 0);
			_ai.Money = 3999;

			var bought = AITransport.BuyCarrier(_ai, board.Battlefield, board.Catalog);

			Assert.AreEqual("Rig", bought?.Type);
			Assert.AreEqual(999, _ai.Money);
		}

		[TestMethod]
		public void BuyCarrier_ACarrierCanAlreadyTakeThem_Null()
		{
			_board.AddBuilding(BuildingType.City, null, 20, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 2, 4);
			_board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Rig", _ai, 10, 4);
			_ai.Money = 50000;

			Assert.IsNull(AITransport.BuyCarrier(_ai, _board.Battlefield, _board.Catalog));
		}

		[TestMethod]
		public void BuyCarrier_NobodyWaiting_Null()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 2, 4);
			_board.AddBuilding(BuildingType.City, null, 3, 0);
			_board.AddUnit("Infantry", _ai, 0, 0);
			_ai.Money = 50000;

			Assert.IsNull(AITransport.BuyCarrier(_ai, _board.Battlefield, _board.Catalog));
		}

		// ----- Across water (#165)

		private bool CanDeliver(string carrier, int x, int y, Unit passenger) => AITransport.CanDeliver(
			_board.Catalog.Definition(carrier), new Point(x, y), passenger, _board.Battlefield);

		[TestMethod]
		public void CanDeliver_ALandCarrierAcrossWideWater_False()
		{
			Columns(3, 5);
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);

			Assert.IsFalse(CanDeliver("Recon", 1, 0, infantry), "it can drop 2 tiles away, onto sea at best");
		}

		[TestMethod]
		public void CanDeliver_ALandCarrierOnLand_True()
		{
			_board.AddBuilding(BuildingType.City, null, 20, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);

			Assert.IsTrue(CanDeliver("Rig", 1, 0, infantry));
		}

		[TestMethod]
		public void CanDeliver_ALanderWithABeachOnEachShore_True()
		{
			Columns(2, 2, "Beach");
			Columns(3, 5);
			Columns(6, 6, "Beach");
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);

			Assert.IsTrue(CanDeliver("Lander", 4, 2, infantry));
		}

		[TestMethod]
		public void CanDeliver_ALanderWithNowhereTheUnitCanBoardIt_False()
		{
			Columns(3, 5);
			Columns(6, 6, "Beach");
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);

			Assert.IsFalse(CanDeliver("Lander", 4, 2, infantry), "the Infantry can't enter sea, and there is no beach on its shore");
		}

		[TestMethod]
		public void CanDeliver_ATransportCopter_True()
		{
			Columns(3, 5);
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);

			Assert.IsTrue(CanDeliver("Transport Copter", 1, 1, infantry));
		}

		[TestMethod]
		public void CanDeliver_AUnitThatCanWalkThere_False()
		{
			_board.AddBuilding(BuildingType.City, null, 6, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);

			Assert.IsFalse(CanDeliver("Rig", 1, 0, infantry), "6 tiles: within 2 × 3, no lift needed");
		}

		[TestMethod]
		public void Think_UnitsWaitingAcrossWideWater_BuysACarrierThatCanCrossIt()
		{
			// Sea 3 tiles wide with a beach on the far side; a Recon from the Factory
			// is cheaper but can't cross, a Lander from the Port can.
			Columns(3, 5);
			Columns(6, 6, "Beach");
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 4);
			_board.AddBuilding(BuildingType.Port, _ai, 2, 4);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			infantry.Moved = true;
			_ai.Money = 10000;

			Think();

			Assert.IsTrue(_ai.Units.Any(u => u.Type == "Lander"), "only a Lander can take the Infantry across");
			Assert.IsFalse(_ai.Units.Any(u => u.Type == "Recon"), "a Recon can't take it anywhere");
		}

		[TestMethod]
		public void Think_ALoadedLandCarrierFacingWideWater_DoesNotDropAndBoardTheSameUnitsAgain()
		{
			// The city is 3 tiles from the Recon's shore, close enough to drop, but
			// across 2 tiles of sea: a drop can only land back on this shore.
			Columns(3, 4);
			_board.AddBuilding(BuildingType.City, null, 5, 0);
			var recon = _board.AddUnit("Recon", _ai, 2, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 2, 0);
			AITransport.Board(infantry, recon, _board.Units);

			NextTurn();
			NextTurn();

			Assert.IsNull(infantry.Carrier, "it got off, or never got back on, a carrier that can't cross");
		}

		[TestMethod]
		public void Think_AnEmptyLander_WaitsWhereTheUnitCanBoardIt()
		{
			// The only tile on this shore that both the Infantry and the Lander can
			// enter is the beach at (3, 0); the sea next to the Infantry is nearer.
			Columns(3, 5);
			_board.Set(3, 0, "Beach");
			Columns(6, 6, "Beach");
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 2, 2);
			infantry.Moved = true;
			var lander = _board.AddUnit("Lander", _ai, 4, 2);

			Think();

			Assert.AreEqual(new Point(3, 0), lander.Position);
		}

		// ----- Defending (#51)

		[TestMethod]
		public void Think_AUnitWithNothingToDo_Defends()
		{
			var tank = _board.AddUnit("Tank", _ai, 0, 0);

			Think();

			Assert.IsTrue(tank.Defending);
		}
	}
}
