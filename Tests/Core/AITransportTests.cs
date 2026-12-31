using System;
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
			unit, new MovementRange(_board.Battlefield, unit, unit.MovingDistance), _board.Battlefield);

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
			_board.Battlefield.Board(aboard, rig);

			Assert.IsFalse(NeedsLift(tank));
			Assert.IsFalse(NeedsLift(neutralizing));
			Assert.IsFalse(NeedsLift(aboard));
			Assert.IsNotNull(city);
		}

		// ----- Boarding

		[TestMethod]
		public void CarrierInReach_FindsTheNearestOwnCarrierWithRoom()
		{
			_board.AddBuilding(BuildingType.City, null, 20, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Rig", _ai, 3, 0);
			var near = _board.AddUnit("Rig", _ai, 1, 1);
			_board.AddUnit("Rig", _red, 1, 0);

			Assert.AreSame(near, CarrierInReach(infantry));
		}

		[TestMethod]
		public void CarrierInReach_TooFarOrFull_Null()
		{
			_board.AddBuilding(BuildingType.City, null, 20, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Rig", _ai, 4, 0);
			var full = _board.AddUnit("Recon", _ai, 1, 0);
			_board.Battlefield.Board(_board.AddUnit("Mech", _ai, 1, 0), full);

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
			_board.Battlefield.Board(infantry, rig);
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
			_board.Battlefield.Board(infantry, rig);
			_board.Battlefield.Board(mech, rig);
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

		private bool CanDeliver(string carrier, int x, int y, Unit passenger) =>
			new AILift(passenger, _board.Battlefield).CanBeMadeBy(_board.Catalog.Definition(carrier), new Point(x, y));

		/// <summary>Plays AI turns until something has happened, and fails after 15 of them.</summary>
		private void PlayUntil(Func<bool> happened, string what)
		{
			for (var turn = 0; turn < 15; ++turn)
			{
				if (happened())
					return;
				NextTurn();
			}
			Assert.Fail($"15 turns without: {what}");
		}

		private Unit AddAboard(string type, Unit carrier)
		{
			var unit = _board.AddUnit(type, _ai, carrier.Position.X, carrier.Position.Y);
			_board.Battlefield.Board(unit, carrier);
			return unit;
		}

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
		public void Think_AUnitWhoseShortWalkIsBlockedByEnemies_FliesOverThem()
		{
			// Sea closes every row but one, and a War Tank stands in the gap.
			Columns(3, 3, "Sea");
			_board.Set(3, 2, "Plains");
			_board.AddBuilding(BuildingType.City, null, 5, 2);
			_board.AddUnit("War Tank", _red, 3, 2);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 2);
			var copter = _board.AddUnit("Transport Copter", _ai, 0, 1);
			Assert.IsTrue(NeedsLift(infantry), "it can't pass the War Tank");

			Assert.AreSame(copter, CarrierInReach(infantry));
		}

		[TestMethod]
		public void CanDeliver_AUnitWithNowhereToStepOff_False()
		{
			Columns(0, 5);
			_board.Set(0, 0, "Beach");
			Columns(6, 6, "Beach");
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);

			Assert.IsFalse(CanDeliver("Lander", 2, 0, infantry), "the Lander can't stop on its tile, the only one there");
		}

		[TestMethod]
		public void CanDeliver_WhereADropWouldLandOnTheNearShore_False()
		{
			// From the only sea tile, at (3, 0), both shores are next to the Lander, and a
			// drop uses the first tile row by row: the near shore.
			Columns(3, 3, "Mountain");
			_board.Set(3, 0, "Sea");
			_board.Set(2, 0, "Beach");
			_board.AddBuilding(BuildingType.City, null, 10, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);

			Assert.IsFalse(CanDeliver("Lander", 3, 0, infantry));
		}

		[TestMethod]
		public void Think_UnitsWaitingAcrossWideWater_BuysACarrierThatCanCrossIt()
		{
			// Sea 3 tiles wide with a beach on the far side; a Recon from the Factory
			// is cheaper but can't cross, a Gunboat from the Port can.
			Columns(3, 5);
			Columns(6, 6, "Beach");
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 4);
			_board.AddBuilding(BuildingType.Port, _ai, 2, 4);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			infantry.Moved = true;
			_ai.Money = 6000;

			Think();

			Assert.AreEqual("Gunboat", _ai.Units.Single(u => u != infantry).Type, "6,000: the cheapest that can take the Infantry across; a 4,000 Recon can't");
			Assert.AreEqual(0, _ai.Money);
		}

		/// <summary>Sea 3 tiles wide with a beach on the far side and a City beyond, and a Factory and a Port on this side.</summary>
		private void AcrossTheStrait()
		{
			Columns(3, 5);
			Columns(6, 6, "Beach");
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 4);
			_board.AddBuilding(BuildingType.Port, _ai, 2, 4);
		}

		[TestMethod]
		public void BuyCarrier_PaysForALander_WhenNothingCheaperCanCross()
		{
			_board = new Board(24, 5, _red, _ai) { Catalog = TestData.CatalogWithPrice("Gunboat", 12000) };
			AcrossTheStrait();
			_board.AddUnit("Infantry", _ai, 0, 0);
			_ai.Money = 10000;

			var bought = AITransport.BuyCarrier(_ai, _board.Battlefield, _board.Catalog);

			Assert.AreEqual("Lander", bought?.Type, "10,000, though a Recon is 4,000");
			Assert.AreEqual(new Point(2, 4), bought.Position);
		}

		[TestMethod]
		public void BuyCarrier_NoneItCanMakeCanCross_Null()
		{
			Columns(3, 5);
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 4);
			_board.AddUnit("Infantry", _ai, 0, 0);
			_ai.Money = 50000;

			Assert.IsNull(AITransport.BuyCarrier(_ai, _board.Battlefield, _board.Catalog));
		}

		[TestMethod]
		public void BuyCarrier_ACarrierThatCantCrossDoesntCount()
		{
			AcrossTheStrait();
			_board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Recon", _ai, 1, 0);
			_ai.Money = 50000;

			Assert.AreEqual("Gunboat", AITransport.BuyCarrier(_ai, _board.Battlefield, _board.Catalog)?.Type);
		}

		[TestMethod]
		public void BuyCarrier_ForAUnitTheCarrierThereCantTake_EvenIfItCanTakeAnother()
		{
			// The Rig can take the Infantry on its own side, but not the one across the strait.
			AcrossTheStrait();
			_board.AddBuilding(BuildingType.City, _red, 0, 0);
			_board.AddUnit("Infantry", _ai, 23, 0);
			_board.AddUnit("Rig", _ai, 22, 0);
			var cutOff = _board.AddUnit("Infantry", _ai, 2, 2);
			_ai.Money = 50000;
			Assert.IsFalse(NeedsLift(cutOff), "the City at (0, 0) is near");
			Assert.IsNull(AITransport.BuyCarrier(_ai, _board.Battlefield, _board.Catalog), "the Rig takes the other one");

			_board.Buildings[0, 0].Player = _ai;

			Assert.AreEqual("Gunboat", AITransport.BuyCarrier(_ai, _board.Battlefield, _board.Catalog)?.Type);
		}

		[TestMethod]
		public void Think_AUnitNoCarrierCanDeliver_StaysOffTheOneNextToIt()
		{
			Columns(3, 5);
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			var rig = _board.AddUnit("Rig", _ai, 1, 0);

			NextTurn();

			Assert.IsNull(CarrierInReach(infantry));
			Assert.IsNull(infantry.Carrier);
			Assert.IsTrue(infantry.Defending, "it goes on with the rest of its turn");
			Assert.IsNull(AITransport.PickUpTile(rig, _board.Battlefield), "nobody to fetch");
		}

		[TestMethod]
		public void Think_AUnitCutOffFromEverything_IsShippedAcrossAndCaptures()
		{
			// The Infantry starts too far from the Port to board there at once.
			AcrossTheStrait();
			var city = _board.Buildings[0, 9];
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_ai.Money = 6000;

			PlayUntil(() => city.Player == _ai, "the City captured");
			Assert.AreEqual(1, _ai.Units.Count(u => u.Definition.CarryCapacity > 0), "one carrier was enough");
		}

		[TestMethod]
		public void Think_AUnitOnTheOnlyTileWhereItCouldBoard_StepsAsideForTheCarrier()
		{
			// Mountains keep the Infantry's side small, and its only beach is under it.
			Columns(3, 5);
			_board.Set(2, 2, "Beach");
			Columns(6, 6, "Beach");
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 2, 2);
			var lander = _board.AddUnit("Lander", _ai, 5, 2);

			NextTurn();

			Assert.AreNotEqual(new Point(2, 2), infantry.Position);
			Assert.AreEqual(new Point(2, 2), lander.Position);
			NextTurn();
			Assert.IsTrue(infantry.Carrier == lander || infantry.Position.X > 5, "it boarded");
		}

		[TestMethod]
		public void Think_ACutOffUnitThatCantGetNearerTheCarrier_Waits()
		{
			// A causeway leads to the only beach, and Tanks fill the part it could walk this turn.
			Columns(0, 8);
			for (var x = 0; x < 5; ++x)
				_board.Set(x, 0, "Plains");
			_board.Set(5, 0, "Beach");
			Columns(9, 9, "Beach");
			_board.AddBuilding(BuildingType.City, null, 12, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			for (var x = 1; x < 4; ++x)
				_board.AddUnit("Tank", _ai, x, 0);
			_board.AddUnit("Lander", _ai, 7, 2);
			Assert.AreEqual(new Point(5, 0), AITransport.MeetingTile(infantry, _board.Battlefield));

			NextTurn();

			Assert.AreEqual(Point.Zero, infantry.Position);
			Assert.IsTrue(infantry.Defending);
		}

		[TestMethod]
		public void MeetingTile_AUnitThatCanWalkToABuilding_Null()
		{
			_board.AddBuilding(BuildingType.City, null, 20, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Rig", _ai, 12, 0);

			Assert.IsNull(AITransport.MeetingTile(infantry, _board.Battlefield), "it sets off on foot, and the Rig comes to it");
		}

		[TestMethod]
		public void Think_ALoadedLanderHalfWayAcross_GoesOnToTheFarShore()
		{
			// Both shores are 2 tiles away: a drop from here would land on the near one.
			Columns(3, 5);
			Columns(6, 6, "Beach");
			_board.AddBuilding(BuildingType.City, null, 9, 0);
			var lander = _board.AddUnit("Lander", _ai, 4, 2);
			var infantry = AddAboard("Infantry", lander);

			NextTurn();

			Assert.IsNull(infantry.Carrier);
			Assert.IsTrue(infantry.Position.X > 5, $"dropped at {infantry.Position}");
		}

		[TestMethod]
		public void Think_ALoadedLander_GoesRoundTheLandInItsWay()
		{
			// Land from the top almost to the bottom: at (5, 0) the Lander is as near the City
			// as it gets this side, and it has to go away from it to get round.
			_board = new Board(24, 12, _red, _ai);
			for (var y = 0; y < 12; ++y)
				for (var x = 0; x < 24; ++x)
					_board.Set(x, y, x == 6 && y < 10 ? "Mountain" : "Sea");
			_board.AddBuilding(BuildingType.City, null, 12, 0);
			_board.Set(12, 0, "Plains");
			_board.Set(11, 0, "Beach");
			_board.AddUnit("Infantry", _red, 23, 11);
			var lander = _board.AddUnit("Lander", _ai, 5, 0);
			var infantry = AddAboard("Infantry", lander);

			PlayUntil(() => infantry.Carrier == null, "the Infantry getting off");

			Assert.IsTrue(infantry.Position.X >= 11, $"dropped at {infantry.Position}");
		}

		[TestMethod]
		public void Think_ALoadedCarrierWithNowhereToGo_LetsItsPassengersOff()
		{
			_board.AddBuilding(BuildingType.City, _ai, 9, 0);
			var rig = _board.AddUnit("Rig", _ai, 0, 0);
			var infantry = AddAboard("Infantry", rig);

			NextTurn();

			Assert.IsNull(infantry.Carrier, "nothing is left to capture");
			Assert.AreEqual(Point.Zero, rig.Position);
		}

		[TestMethod]
		public void Think_ALoadedLanderWithNowhereToGoAndNoShoreNear_KeepsItsPassengers()
		{
			Columns(0, 20);
			var lander = _board.AddUnit("Lander", _ai, 2, 2);
			var infantry = AddAboard("Infantry", lander);

			NextTurn();

			Assert.AreSame(lander, infantry.Carrier);
			Assert.AreEqual(new Point(2, 2), lander.Position);
			Assert.IsTrue(lander.Defending);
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
			_board.Battlefield.Board(infantry, recon);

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

		[TestMethod]
		public void Think_AnEmptyLanderFarAway_SailsToTheOnlyBeach()
		{
			Columns(3, 21);
			_board.Set(3, 0, "Beach");
			Columns(22, 22, "Beach");
			_board.AddBuilding(BuildingType.City, null, 23, 0);
			_board.AddUnit("Infantry", _ai, 2, 2);
			var lander = _board.AddUnit("Lander", _ai, 12, 0);

			NextTurn();

			Assert.AreEqual(new Point(6, 0), lander.Position, "a full move nearer");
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
