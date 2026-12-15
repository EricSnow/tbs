using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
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

		private void Think() => _ai.Think(_board.Terrains, _board.Buildings, _board.Units, _board.Catalog);

		private bool NeedsLift(Unit unit) => AITransport.NeedsLift(unit, _board.Terrains, _board.Buildings, _board.Units);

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

			Assert.AreSame(near, AITransport.CarrierInReach(infantry, _board.Terrains, _board.Units));
		}

		[TestMethod]
		public void CarrierInReach_TooFarOrFull_Null()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Rig", _ai, 4, 0);
			var full = _board.AddUnit("Recon", _ai, 1, 0);
			AITransport.Board(_board.AddUnit("Mech", _ai, 1, 0), full, _board.Units);

			Assert.IsNull(AITransport.CarrierInReach(infantry, _board.Terrains, _board.Units));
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
			Assert.AreEqual(new Vector2(3, 0), infantry.Position);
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

			Assert.AreEqual(6, AITransport.Distance(rig.Position, Vector2.Zero), "a full move towards the city");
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

			Assert.IsTrue(AITransport.Distance(rig.Position, new Vector2(9, 0)) <= Unit.DropDistance + 1);
			Assert.AreEqual(0, rig.Cargo.Count);
			CollectionAssert.IsSubsetOf(new[] { infantry, mech }, _board.Units);
			Assert.IsTrue(infantry.Moved && mech.Moved, "dropped units are done for the turn");
			Assert.IsTrue(AITransport.Distance(infantry.Position, rig.Position) <= Unit.DropDistance);
		}

		[TestMethod]
		public void Think_AnEmptyCarrier_GoesToFetchAUnitWaitingForALift()
		{
			_board.AddBuilding(BuildingType.City, null, 20, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			infantry.Moved = true;
			var rig = _board.AddUnit("Rig", _ai, 12, 4);

			Think();

			Assert.IsTrue(AITransport.Distance(rig.Position, infantry.Position) < 12);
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

			var bought = _ai.Units.Single(u => u.Position == new Vector2(2, 4));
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

			Assert.IsNull(AITransport.BuyCarrier(_ai, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog));
		}

		[TestMethod]
		public void BuyCarrier_PaysTheCataloguesPrice()
		{
			var board = new Board(24, 5, _red, _ai) { Catalog = TestData.CatalogWithPrice("Rig", 3000) };
			board.AddBuilding(BuildingType.City, null, 20, 0);
			board.AddBuilding(BuildingType.Factory, _ai, 2, 4);
			board.AddUnit("Infantry", _ai, 0, 0);
			_ai.Money = 3999;

			var bought = AITransport.BuyCarrier(_ai, board.Terrains, board.Buildings, board.Units, board.Catalog);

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

			Assert.IsNull(AITransport.BuyCarrier(_ai, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog));
		}

		[TestMethod]
		public void BuyCarrier_NobodyWaiting_Null()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 2, 4);
			_board.AddBuilding(BuildingType.City, null, 3, 0);
			_board.AddUnit("Infantry", _ai, 0, 0);
			_ai.Money = 50000;

			Assert.IsNull(AITransport.BuyCarrier(_ai, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog));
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
