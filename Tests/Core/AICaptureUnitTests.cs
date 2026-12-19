using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>The AI buys and plays units that can capture (#50).</summary>
	[TestClass]
	public class AICaptureUnitTests
	{
		private Player _human;
		private PlayerAI _ai;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_human = new Player(1, 1);
			_ai = new PlayerAI(2, 2);
			_board = new Board(9, 9, _human, _ai);
		}

		// ---- Step 1: purchase history ----

		[TestMethod]
		public void ANewAI_HasNotBoughtACaptureUnit()
		{
			Assert.IsFalse(_ai.BoughtCaptureUnitRecently);
		}

		[TestMethod]
		public void ACaptureUnitBought_CountsThisTurnAndTheNext_ButNotAfter()
		{
			_ai.RecordPurchase(_board.Catalog.Create("Infantry", _ai, Point.Zero));
			Assert.IsTrue(_ai.BoughtCaptureUnitRecently, "this turn");

			_ai.StartTurn();
			Assert.IsTrue(_ai.BoughtCaptureUnitRecently, "its previous turn");

			_ai.StartTurn();
			Assert.IsFalse(_ai.BoughtCaptureUnitRecently, "two turns ago");
		}

		[TestMethod]
		public void OtherUnitsBought_DontCount()
		{
			_ai.RecordPurchase(_board.Catalog.Create("Tank", _ai, Point.Zero));

			Assert.IsFalse(_ai.BoughtCaptureUnitRecently);
		}

		[TestMethod]
		public void BuyingAgain_KeepsItRecent()
		{
			_ai.RecordPurchase(_board.Catalog.Create("Mech", _ai, Point.Zero));
			_ai.StartTurn();
			_ai.RecordPurchase(_board.Catalog.Create("Bike", _ai, Point.Zero));
			_ai.StartTurn();

			Assert.IsTrue(_ai.BoughtCaptureUnitRecently, "the bike was bought on its previous turn");
		}

		[TestMethod]
		public void BuyUnits_RemembersACaptureUnitBought()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 4, 4);
			_board.AddUnit("Infantry", _human, 0, 0);
			_ai.Money = 1500;

			AIPurchasing.BuyUnits(_ai, _board.Buildings, _board.Units, DecisionFactory.CreateDefault(), _board.Catalog);

			Assert.IsTrue(_ai.BoughtCaptureUnitRecently, "it bought infantry");
		}

		[TestMethod]
		public void PlayingTurnsInAGame_MovesTheHistoryOn()
		{
			// The AI's only building is its factory, so it earns 1000 a turn: enough
			// for infantry on its first turn (500 + 1000), not on its second.
			var ai = new PlayerAI(2, 2, 500);
			var board = new Board(9, 9, _human, ai);
			board.AddUnit("Infantry", _human, 0, 0);
			board.AddBuilding(BuildingType.Factory, ai, 8, 8);
			var session = board.Session();

			session.EndTurn(); // the AI gets 1000 income, has 1500 and buys infantry
			Assert.IsTrue(ai.BoughtCaptureUnitRecently, "bought on this turn");

			session.EndTurn(); // the AI's next turn: its own previous turn still counts
			Assert.IsTrue(ai.BoughtCaptureUnitRecently, "bought on its previous turn");
		}

		// ---- Step 2: buying one first ----

		[TestMethod]
		public void RequestFor_CountsCaptureUnitsAndBuildingsToCapture()
		{
			var factory = _board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, null, 1, 0);
			_board.AddBuilding(BuildingType.Headquarter, _human, 2, 0);
			_board.AddBuilding(BuildingType.City, _human, 3, 0);
			_board.AddBuilding(BuildingType.City, _ai, 4, 0);
			_board.AddUnit("Infantry", _ai, 5, 5);
			var recon = _board.AddUnit("Recon", _ai, 6, 6);
			AITransport.Board(_board.AddUnit("Mech", _ai, 6, 5), recon, _board.Units);
			_board.AddUnit("Tank", _ai, 7, 7);
			_board.AddUnit("Infantry", _ai, 7, 8).Life = 0;
			_board.AddUnit("Infantry", _human, 8, 8);

			var request = AIPurchasing.RequestFor(_ai, new[] { factory }, _board.Buildings, _board.Units, AIPurchasing.Options(_board.Catalog));

			Assert.AreEqual(3, request.CaptureUnits, "the infantry, the recon and the mech aboard it; not the dead one");
			Assert.AreEqual(3, request.CapturableBuildings, "the neutral city and the enemy's HQ and city");
			Assert.IsFalse(request.BoughtCaptureUnitRecently);

			_ai.RecordPurchase(_board.Catalog.Create("Bike", _ai, Point.Zero));
			Assert.IsTrue(AIPurchasing.RequestFor(_ai, new[] { factory }, _board.Buildings, _board.Units, AIPurchasing.Options(_board.Catalog))
				.BoughtCaptureUnitRecently);
		}

		[TestMethod]
		public void BuyUnits_BuysOneCaptureUnit_ThenTheOtherRulesShareTheMoney()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 2, 0);
			_board.AddBuilding(BuildingType.City, null, 4, 4);
			_board.AddUnit("Infantry", _human, 8, 8);
			_board.AddUnit("Infantry", _human, 8, 7);
			_board.AddUnit("Infantry", _human, 8, 6);
			_ai.Money = 9000;

			var bought = AIPurchasing.BuyUnits(_ai, _board.Buildings, _board.Units, DecisionFactory.CreateDefault(), _board.Catalog);

			// No units that can capture: a Recon (4000). Then 0 against 3 on land at the
			// start of the turn, so the AI aims for 4: 5000 shared between the 2 free
			// factories buys a Mech each (#97).
			CollectionAssert.AreEqual(new[] { "Recon", "Mech", "Mech" }, bought.Select(u => u.Type).ToArray());
			Assert.AreEqual(0, _ai.Money);
		}

		[TestMethod]
		public void BuyUnits_ACaptureUnitBoughtLastTurn_BuysNoneThisTurn()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_board.AddUnit("Infantry", _human, 8, 8);
			_ai.Money = 9000;
			_ai.RecordPurchase(_board.Catalog.Create("Infantry", new Player(0, 1), Point.Zero));
			_ai.StartTurn();

			var bought = AIPurchasing.BuyUnits(_ai, _board.Buildings, _board.Units, DecisionFactory.CreateDefault(), _board.Catalog);

			Assert.IsFalse(bought.Single().CanCapture, "no units, an enemy can capture: the best land unit");
		}

		// ---- Step 3: heading for buildings ----

		private void Think() => _ai.Think(_board.Terrains, _board.Buildings, _board.Units, _board.Catalog);

		private Building HeadFor(Unit unit, HashSet<Building> claimed) =>
			AICapture.MoveTowardsABuilding(unit, _board.Terrains, _board.Buildings, _board.Units, claimed);

		private static float Tiles(Point a, Point b) => System.Math.Abs(a.X - b.X) + System.Math.Abs(a.Y - b.Y);

		[TestMethod]
		public void Think_NothingInReach_HeadsForTheNearestBuildingRatherThanTheHeadquarters()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, null, 8, 0);
			_board.AddBuilding(BuildingType.Headquarter, _human, 8, 8);

			Think();

			Assert.AreEqual(new Point(3, 0), infantry.Position, "3 tiles towards the city");
			Assert.IsTrue(infantry.Defending);
		}

		[TestMethod]
		public void Think_OtherUnits_StillHeadForTheHeadquarters()
		{
			var tank = _board.AddUnit("Tank", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, null, 8, 0);
			_board.AddBuilding(BuildingType.Headquarter, _human, 0, 8);

			Think();

			Assert.AreEqual(2f, Tiles(tank.Position, new Point(0, 8)), "6 tiles closer to the headquarters");
		}

		[TestMethod]
		public void Think_TwoUnits_HeadForDifferentBuildings()
		{
			var first = _board.AddUnit("Infantry", _ai, 0, 0);
			var second = _board.AddUnit("Infantry", _ai, 1, 0);
			_board.AddBuilding(BuildingType.City, null, 8, 0);
			_board.AddBuilding(BuildingType.City, null, 0, 8);

			Think();

			Assert.AreEqual(new Point(3, 0), first.Position, "the first unit takes the city at (8, 0)");
			Assert.AreEqual(6f, Tiles(second.Position, new Point(0, 8)), "so the second heads for the other one");
		}

		[TestMethod]
		public void MoveTowardsABuilding_ClaimsTheBuilding()
		{
			var first = _board.AddUnit("Infantry", _ai, 0, 0);
			var second = _board.AddUnit("Infantry", _ai, 0, 1);
			var near = _board.AddBuilding(BuildingType.City, null, 8, 0);
			var far = _board.AddBuilding(BuildingType.City, null, 8, 8);
			var claimed = new HashSet<Building>();

			Assert.AreSame(near, HeadFor(first, claimed));
			Assert.AreSame(far, HeadFor(second, claimed));
			CollectionAssert.AreEquivalent(new[] { near, far }, claimed.ToArray());
			Assert.IsNull(HeadFor(_board.Catalog.Create("Infantry", _ai, new Point(4, 4)), claimed), "nothing left");
		}

		[TestMethod]
		public void MoveTowardsABuilding_SkipsBuildingsItCantWalkTo()
		{
			// A city on an island, nearer than the one on the mainland.
			var infantry = _board.AddUnit("Infantry", _ai, 0, 4);
			var island = _board.AddBuilding(BuildingType.City, null, 4, 4);
			_board.Set(3, 4, "Sea").Set(5, 4, "Sea").Set(4, 3, "Sea").Set(4, 5, "Sea");
			var mainland = _board.AddBuilding(BuildingType.City, null, 0, 8);

			Assert.AreSame(mainland, HeadFor(infantry, new HashSet<Building>()));
			Assert.AreEqual(new Point(0, 7), infantry.Position);
			Assert.IsNull(HeadFor(infantry, new HashSet<Building> { mainland }), "the island is all that's left");
			Assert.IsNotNull(island);
		}

		[TestMethod]
		public void MoveTowardsABuilding_SkipsOwnBuildingsAndOnesItsUnitsAreCapturing()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, _ai, 2, 0);
			_board.AddBuilding(BuildingType.City, null, 4, 0);
			_board.AddUnit("Mech", _ai, 4, 0);
			var free = _board.AddBuilding(BuildingType.Headquarter, _human, 0, 8);

			Assert.AreSame(free, HeadFor(infantry, new HashSet<Building>()));
		}

		[TestMethod]
		public void MoveTowardsABuilding_PrefersTheShorterWalk()
		{
			// Both cities are 4 tiles away, but a row of mountains (2 to cross on
			// foot) lies on the way to the first one.
			var infantry = _board.AddUnit("Infantry", _ai, 4, 4);
			var slow = _board.AddBuilding(BuildingType.City, null, 4, 0);
			var quick = _board.AddBuilding(BuildingType.City, null, 4, 8);
			for (var x = 0; x < 9; ++x)
				_board.Set(x, 2, "Mountain");

			Assert.AreSame(quick, HeadFor(infantry, new HashSet<Building>()));
			Assert.IsNotNull(slow);
		}

		[TestMethod]
		public void MoveTowardsABuilding_PrefersTheShorterWalk_WhenItIsTriedFirst()
		{
			// Both cities are 2 tiles away: 3 to walk to the first one, 4 to the second (#132).
			var board = new Board(5, 1, _human, _ai);
			board.Set(1, 0, "Mountain").Set(3, 0, "Mountain").Set(4, 0, "Mountain");
			var infantry = board.AddUnit("Infantry", _ai, 2, 0);
			var quick = board.AddBuilding(BuildingType.City, null, 0, 0);
			board.AddBuilding(BuildingType.City, null, 4, 0);

			var target = AICapture.MoveTowardsABuilding(infantry, board.Terrains, board.Buildings, board.Units, new HashSet<Building>());

			Assert.AreSame(quick, target);
		}

		// ---- Step 4: when a unit that can capture attacks instead ----

		private bool Threatened(Unit unit, int x, int y) =>
			AICapture.Threatened(unit, new Point(x, y), _board.Terrains, _board.Buildings, _board.Units);

		[TestMethod]
		public void Threatened_ByAnEnemyThatCanMoveAndHitIt()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Tank", _human, 8, 0);

			Assert.IsTrue(Threatened(infantry, 1, 0), "7 tiles: the tank's move (6) plus its range (1)");
			Assert.IsFalse(Threatened(infantry, 0, 0), "8 tiles");
		}

		[TestMethod]
		public void Threatened_ByUnitsThatFireFromAfar_OnlyWithinTheirRange()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Artillery", _human, 5, 5);

			Assert.IsTrue(Threatened(infantry, 5, 2), "3 tiles");
			Assert.IsTrue(Threatened(infantry, 5, 3), "2 tiles");
			Assert.IsFalse(Threatened(infantry, 5, 4), "it can't fire at a neighbour");
			Assert.IsFalse(Threatened(infantry, 5, 1), "4 tiles: it can't move and fire");
		}

		[TestMethod]
		public void Threatened_NotByUnitsThatCantHurtIt_OwnUnitsOrDeadOnes()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Transport Copter", _human, 1, 1);
			_board.AddUnit("Tank", _ai, 2, 2);
			_board.AddUnit("Tank", _human, 3, 3).Life = 0;

			Assert.IsFalse(Threatened(infantry, 1, 0));
		}

		[TestMethod]
		public void Think_ThreatenedWhereItWouldGo_AttacksInstead()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, null, 8, 0);
			var enemy = _board.AddUnit("Infantry", _human, 0, 1);

			Think();

			Assert.AreEqual(Point.Zero, infantry.Position, "(3, 0) is in reach of the enemy infantry");
			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void Think_NotThreatened_WalksPastAnEnemy()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, null, 8, 0);
			var artillery = _board.AddUnit("Artillery", _human, 0, 2);

			Think();

			Assert.AreEqual(new Point(3, 0), infantry.Position, "5 tiles from the artillery, out of its range");
			Assert.AreEqual(100, artillery.Life, "it could have attacked it from (0, 1)");
		}

		[TestMethod]
		public void Think_AMech_AttacksAVehicle_EvenWhenNotThreatened()
		{
			var mech = _board.AddUnit("Mech", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, null, 8, 0);
			var artillery = _board.AddUnit("Artillery", _human, 0, 2);

			Think();

			Assert.AreEqual(new Point(0, 1), mech.Position);
			Assert.IsTrue(artillery.Life < 100);
		}

		[TestMethod]
		public void Think_AMech_LeavesOtherUnitsAlone_WhenNotThreatened()
		{
			var mech = _board.AddUnit("Mech", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, null, 8, 0);
			var copter = _board.AddUnit("Transport Copter", _human, 0, 2);

			Think();

			Assert.AreEqual(new Point(2, 0), mech.Position, "on its way to the city");
			Assert.AreEqual(100, copter.Life, "a helicopter, not a vehicle; and it can't fire back");
		}

		[TestMethod]
		public void Think_NoBuildingToHeadFor_AttacksAsBefore()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			var artillery = _board.AddUnit("Artillery", _human, 0, 2);
			// On a road: on plains its defence star (#85) would cut the 10 damage under the AI's threshold.
			_board.Set(0, 2, "Road");

			Think();

			Assert.AreEqual(new Point(0, 1), infantry.Position);
			Assert.IsTrue(artillery.Life < 100);
		}

		[TestMethod]
		public void Think_CapturingStillComesFirst()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			var city = _board.AddBuilding(BuildingType.City, null, 2, 0);
			var enemy = _board.AddUnit("Infantry", _human, 0, 1);

			Think();

			Assert.AreEqual(new Point(2, 0), infantry.Position);
			Assert.AreSame(_ai, city.Player);
			Assert.AreEqual(100, enemy.Life);
		}
	}
}
