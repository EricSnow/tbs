using System.Collections.Generic;
using System.Linq;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	[TestClass]
	public class AIPurchasingTests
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

		private List<Unit> Buy() => AIPurchasing.BuyUnits(_ai, _board.Battlefield, DecisionFactory.CreateDefault(), _board.Catalog);

		/// <summary>
		/// The AI bought a unit that can capture this turn, so the rule that buys one
		/// first (#50) leaves the purchase to the other rules.
		/// </summary>
		private void CaptureUnitBoughtThisTurn() => _ai.RecordPurchase(_board.Catalog.Create("Infantry", new Player(0, 1), Point.Zero));

		// ---- Step 6: requests from the game state ----

		[TestMethod]
		public void CategoryOf_FollowsHowUnitsMove()
		{
			Assert.AreEqual(UnitCategory.Land, AIPurchasing.CategoryOf(MoveType.Infantry));
			Assert.AreEqual(UnitCategory.Land, AIPurchasing.CategoryOf(MoveType.Tank));
			Assert.AreEqual(UnitCategory.Sea, AIPurchasing.CategoryOf(MoveType.Ship));
			Assert.AreEqual(UnitCategory.Sea, AIPurchasing.CategoryOf(MoveType.Transport));
			Assert.AreEqual(UnitCategory.Air, AIPurchasing.CategoryOf(MoveType.Air));
		}

		[TestMethod]
		public void Options_AreTheUnitsBuildingsMake()
		{
			var options = AIPurchasing.Options(_board.Catalog);
			UnitOption Find(string type) => options.Single(o => o.Type == type);

			Assert.AreEqual(new UnitOption("Infantry", UnitCategory.Land, 1500, "Factory"), Find("Infantry") with { Attack = 0, Toughness = 0, Movement = 0, CanCapture = false });
			Assert.AreEqual(new UnitOption("Lander", UnitCategory.Sea, 10000, "Port"), Find("Lander") with { Attack = 0, Toughness = 0, Movement = 0 });
			Assert.AreEqual(new UnitOption("Fighter", UnitCategory.Air, 20000, "Airport"), Find("Fighter") with { Attack = 0, Toughness = 0, Movement = 0 });
			Assert.AreEqual(AIPurchasing.AttackValue("Tank", _board.Catalog), Find("Tank").Attack);
			Assert.AreEqual(AIPurchasing.Toughness("Tank", _board.Catalog), Find("Tank").Toughness);
			Assert.AreEqual(6, Find("Tank").Movement);
			Assert.AreEqual(9, Find("Fighter").Movement);
			Assert.IsTrue(Find("Infantry").CanCapture);
			Assert.IsTrue(Find("Recon").CanCapture);
			Assert.IsFalse(Find("Tank").CanCapture);
			Assert.IsFalse(options.Any(o => o.Type == "Seaplane"), "made by carriers, not buildings");
			Assert.AreEqual(26, options.Count);
		}

		[TestMethod]
		public void Options_ComeFromTheGivenCatalogue()
		{
			var options = AIPurchasing.Options(TestData.CatalogWithPrice("Infantry", 900));

			Assert.AreEqual(900, options.Single(o => o.Type == "Infantry").Price);
		}

		[TestMethod]
		public void BaseDamage_IsTheBestWeaponsDamage()
		{
			Assert.AreEqual(75, _board.Catalog.BaseDamage("Tank", "Infantry"), "machine gun");
			Assert.AreEqual(85, _board.Catalog.BaseDamage("Tank", "Recon"), "cannon beats machine gun");
			Assert.AreEqual(0, _board.Catalog.BaseDamage("Tank", "Fighter"), "can't hit aircraft");
			Assert.AreEqual(0, _board.Catalog.BaseDamage("Tank", "Dragon"), "unknown type");
			Assert.AreEqual(27, _board.Catalog.Types.Count());
		}

		[TestMethod]
		public void AttackValue_IsTheAverageDamageAgainstEveryType()
		{
			Assert.AreEqual(_board.Catalog.Types.Average(t => _board.Catalog.BaseDamage("Tank", t)), AIPurchasing.AttackValue("Tank", _board.Catalog));
			Assert.AreEqual(0, AIPurchasing.AttackValue("Transport Copter", _board.Catalog), "no weapons");
			Assert.AreEqual(AIPurchasing.AttackValue("Infantry", _board.Catalog), AIPurchasing.AttackValue("Rig", _board.Catalog), "the same machine gun (#41)");
			Assert.IsTrue(AIPurchasing.AttackValue("Mech", _board.Catalog) > AIPurchasing.AttackValue("Bike", _board.Catalog));
			Assert.IsTrue(AIPurchasing.AttackValue("Medium Tank", _board.Catalog) > AIPurchasing.AttackValue("Missile Truck", _board.Catalog));
		}

		[TestMethod]
		public void Toughness_IsHowManyAverageHitsItTakes()
		{
			Assert.IsTrue(AIPurchasing.Toughness("War Tank", _board.Catalog) > AIPurchasing.Toughness("Tank", _board.Catalog));
			Assert.IsTrue(AIPurchasing.Toughness("Tank", _board.Catalog) > AIPurchasing.Toughness("Infantry", _board.Catalog));
			Assert.IsTrue(AIPurchasing.Toughness("Infantry", _board.Catalog) > 1, "it takes more than one average hit");
			Assert.AreEqual(double.MaxValue, AIPurchasing.Toughness("Dragon", _board.Catalog), "nothing can hurt an unknown type");
		}

		[TestMethod]
		public void SamePriceUnits_AreChosenByTheirStats()
		{
			// At 7000 Anti-Air and Tank tie on price; Anti-Air's average attack is higher
			// (it hits infantry and aircraft very hard), so it comes first.
			Assert.IsTrue(AIPurchasing.AttackValue("Anti-Air", _board.Catalog) > AIPurchasing.AttackValue("Tank", _board.Catalog));
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_board.AddUnit("Infantry", _human, 8, 8);
			_board.AddUnit("Infantry", _human, 8, 7);
			_board.AddUnit("Tank", _ai, 5, 5);
			_ai.Money = 2500;

			Assert.AreEqual("Mech", Buy().Single().Type, "Mech and Bike cost 2500; the mech hits harder");
		}

		[TestMethod]
		public void FreeProductionBuildings_AreTheAIsFreeFactoriesPortsAndAirports()
		{
			var free = _board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			var occupied = _board.AddBuilding(BuildingType.Port, _ai, 1, 0);
			var deadOnIt = _board.AddBuilding(BuildingType.Airport, _ai, 2, 0);
			_board.AddBuilding(BuildingType.City, _ai, 3, 0);
			_board.AddBuilding(BuildingType.Factory, _human, 4, 0);
			_board.AddBuilding(BuildingType.Factory, null, 5, 0);
			_board.AddUnit("Lander", _ai, 1, 0);
			_board.AddUnit("Fighter", _human, 2, 0).Life = 0;

			var result = AIPurchasing.FreeProductionBuildings(_ai, _board.Battlefield, _board.Catalog).ToList();

			CollectionAssert.AreEqual(new[] { free, deadOnIt }, result);
			Assert.IsFalse(result.Contains(occupied));
		}

		/// <summary>#173.</summary>
		[TestMethod]
		[DataRow(BuildingType.Port, "Plains")]
		[DataRow(BuildingType.Factory, "Mountain")]
		public void FreeProductionBuildings_LeavesOutOneWhereSomeOfItsUnitsCantStand(BuildingType type, string terrain)
		{
			_ai.Money = 100000;
			_board.AddBuilding(type, _ai, 0, 0);
			_board.Set(0, 0, terrain);

			Assert.AreEqual(0, AIPurchasing.FreeProductionBuildings(_ai, _board.Battlefield, _board.Catalog).Count());
			Assert.AreEqual(0, Buy().Count);
		}

		[TestMethod]
		public void RequestFor_DescribesTheSituation()
		{
			var factory = _board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			var port = _board.AddBuilding(BuildingType.Port, _ai, 1, 0);
			_board.AddUnit("Tank", _ai, 5, 5);
			_board.AddUnit("Fighter", _ai, 5, 6);
			_board.AddUnit("Infantry", _human, 8, 8);
			_board.AddUnit("Cruiser", _human, 8, 7);
			_board.AddUnit("Tank", _human, 8, 6).Life = 0;
			_ai.Money = 12000;

			var request = AIPurchasing.RequestFor(_ai, new[] { factory, port }, _board.Battlefield, AIPurchasing.Options(_board.Catalog),
				new UnitCounts(1, 0, 0));

			Assert.AreEqual(12000, request.Money);
			CollectionAssert.AreEqual(new[] { "Factory", "Port" }, request.FreeBuildings.ToArray());
			Assert.AreEqual(new UnitCounts(1, 0, 1), request.Own);
			Assert.AreEqual(new UnitCounts(1, 1, 0), request.Enemies, "dead units don't count");
			Assert.IsTrue(request.EnemyCanCapture);
			Assert.AreEqual(new UnitCounts(1, 0, 0), request.BoughtThisTurn);
			Assert.AreEqual(UnitCounts.None, AIPurchasing.RequestFor(_ai, new[] { factory }, _board.Battlefield, AIPurchasing.Options(_board.Catalog)).BoughtThisTurn);
		}

		[TestMethod]
		public void RequestFor_EnemiesAreTheStrongestPlayerInEachGrouping()
		{
			var other = new PlayerAI(3, 3);
			var board = new Board(9, 9, _human, _ai, other);
			var factory = board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			board.AddUnit("Tank", _human, 5, 5);
			board.AddUnit("Tank", _human, 5, 4);
			board.AddUnit("Tank", other, 5, 6);
			board.AddUnit("Lander", other, 5, 7);

			var request = AIPurchasing.RequestFor(_ai, new[] { factory }, board.Battlefield, AIPurchasing.Options(board.Catalog));

			Assert.AreEqual(new UnitCounts(2, 1, 0), request.Enemies, "land from the human, sea from the other AI; not 3 land units");
			Assert.IsFalse(request.EnemyCanCapture);
		}

		// ---- Step 7: buying ----

		[TestMethod]
		public void BuyUnits_BuysAtAFreeFactory_AndTheUnitWaitsUntilNextTurn()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 4, 4);
			_board.AddUnit("Infantry", _human, 0, 0);
			_ai.Money = 6000;
			CaptureUnitBoughtThisTurn();

			var bought = Buy();

			Assert.AreEqual(1, bought.Count);
			var unit = bought[0];
			Assert.AreEqual("Artillery", unit.Type, "no units and an enemy can capture: the best land unit for 6000");
			Assert.AreEqual(new Point(4, 4), unit.Position);
			Assert.AreSame(_ai, unit.Player);
			Assert.IsTrue(unit.Moved);
			Assert.AreEqual(0, _ai.Money);
			CollectionAssert.Contains(_board.Units, unit);
			CollectionAssert.Contains(_ai.Units, unit);
		}

		[TestMethod]
		public void BuyUnits_OutnumberedByTwoOrMore_SharesTheMoneyBetweenTheFactories()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 2, 0);
			_board.AddUnit("Infantry", _human, 8, 8);
			_board.AddUnit("Infantry", _human, 8, 7);
			_board.AddUnit("Infantry", _human, 8, 6);
			_ai.Money = 9000;
			CaptureUnitBoughtThisTurn();

			var bought = Buy();

			// 0 against 3: the AI wants 4, and has 3 factories. 3000 each buys a Mech
			// (it hits harder than the Bike); 6500 for 2 buys another; then 4000 for one.
			CollectionAssert.AreEqual(new[] { "Mech", "Mech", "Recon" }, bought.Select(u => u.Type).ToArray());
			Assert.AreEqual(0, _ai.Money);
		}

		[TestMethod]
		public void BuyUnits_OutnumberedAtSea_BuysAtThePortEvenIfAFactoryComesFirst()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_board.AddBuilding(BuildingType.Port, _ai, 1, 0);
			_board.AddUnit("Tank", _ai, 4, 4);
			_board.AddUnit("Tank", _human, 8, 8);
			_board.AddUnit("Gunboat", _human, 8, 0);
			_ai.Money = 7000;
			CaptureUnitBoughtThisTurn();

			var bought = Buy();

			Assert.AreEqual("Gunboat", bought.Single().Type, "not a land unit at the factory, which comes first");
			Assert.AreEqual(new Point(1, 0), bought[0].Position);
			Assert.AreEqual(1000, _ai.Money);
		}

		[TestMethod]
		public void BuyUnits_StopsWhenNotOutnumbered()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 0);
			_board.AddUnit("Infantry", _human, 8, 8);
			_ai.Money = 9000;
			CaptureUnitBoughtThisTurn();

			var bought = Buy();

			Assert.AreEqual(1, bought.Count, "one unit evens the numbers; the AI then saves its money");
			Assert.AreEqual(2000, _ai.Money);
		}

		[TestMethod]
		public void BuyUnits_SkipsOccupiedBuildings()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_board.AddUnit("Infantry", _human, 0, 0);
			_ai.Money = 9000;

			Assert.AreEqual(0, Buy().Count);
			Assert.AreEqual(9000, _ai.Money);
		}

		[TestMethod]
		public void BuyUnits_WithoutMoney_BuysNothing()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_board.AddUnit("Infantry", _human, 8, 8);

			Assert.AreEqual(0, Buy().Count);
		}

		[TestMethod]
		public void Handler_ChecksTheBuildingIsStillUsable()
		{
			var factory = _board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			var tank = PurchaseResponse.Buy(new UnitOption("Tank", UnitCategory.Land, 7000, "Factory"), PurchasePriority.Land, "");
			var lander = PurchaseResponse.Buy(new UnitOption("Lander", UnitCategory.Sea, 10000, "Port"), PurchasePriority.Sea, "");
			_ai.Money = 20000;

			Assert.IsFalse(new PurchaseHandler(_ai, factory, _board.Battlefield, _board.Catalog).Handle(lander), "a factory doesn't make landers");

			_ai.Money = 6000;
			Assert.IsFalse(new PurchaseHandler(_ai, factory, _board.Battlefield, _board.Catalog).Handle(tank), "too expensive");

			_ai.Money = 20000;
			factory.Player = _human;
			Assert.IsFalse(new PurchaseHandler(_ai, factory, _board.Battlefield, _board.Catalog).Handle(tank), "captured");

			factory.Player = _ai;
			var handler = new PurchaseHandler(_ai, factory, _board.Battlefield, _board.Catalog);
			Assert.IsTrue(handler.Handle(tank));
			Assert.AreEqual("Tank", handler.Bought.Type);
			Assert.IsFalse(new PurchaseHandler(_ai, factory, _board.Battlefield, _board.Catalog).Handle(tank), "now occupied");
		}

		[TestMethod]
		public void Handler_ChargesTheCataloguesPrice()
		{
			var factory = _board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			var infantry = PurchaseResponse.Buy(new UnitOption("Infantry", UnitCategory.Land, 900, "Factory"), PurchasePriority.Land, "");
			_ai.Money = 1000;

			Assert.IsTrue(new PurchaseHandler(_ai, factory, _board.Battlefield, TestData.CatalogWithPrice("Infantry", 900)).Handle(infantry));
			Assert.AreEqual(100, _ai.Money);
		}

		[TestMethod]
		public void BuyUnits_UsesTheDecisionFromTheFactory()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_ai.Money = 50000;
			var decision = A.Fake<IDecision<PurchaseRequest, PurchaseResponse>>();
			A.CallTo(() => decision.Decide(A<PurchaseRequest>._))
				.Returns(PurchaseResponse.Buy(new UnitOption("Infantry", UnitCategory.Land, 1500, "Factory"), PurchasePriority.Land, "test"));
			var factory = new DecisionFactory();
			factory.Register(PurchaseDecision.DecisionName, () => decision);

			var bought = AIPurchasing.BuyUnits(_ai, _board.Battlefield, factory, _board.Catalog);

			Assert.AreEqual("Infantry", bought.Single().Type);
			A.CallTo(() => decision.Decide(A<PurchaseRequest>.That.Matches(r => r.Money == 50000 && r.FreeBuildings.Single() == "Factory")))
				.MustHaveHappenedOnceExactly();
			A.CallTo(() => decision.Decide(A<PurchaseRequest>.That.Matches(r => r.FreeBuildings.Count == 0 && r.BoughtThisTurn.Land == 1)))
				.MustHaveHappenedOnceExactly();
		}

		[TestMethod]
		public void BuyUnits_StopsWhenTheDecisionNamesNoFreeBuilding()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_ai.Money = 50000;
			var decision = A.Fake<IDecision<PurchaseRequest, PurchaseResponse>>();
			A.CallTo(() => decision.Decide(A<PurchaseRequest>._))
				.Returns(PurchaseResponse.Buy(new UnitOption("Fighter", UnitCategory.Air, 20000, "Airport"), PurchasePriority.Air, "test"));
			var factory = new DecisionFactory();
			factory.Register(PurchaseDecision.DecisionName, () => decision);

			Assert.AreEqual(0, AIPurchasing.BuyUnits(_ai, _board.Battlefield, factory, _board.Catalog).Count);
			Assert.AreEqual(50000, _ai.Money);
		}

		[TestMethod]
		public void BuyUnits_StopsWhenThePurchaseCantBeMade()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_ai.Money = 1000;
			var decision = A.Fake<IDecision<PurchaseRequest, PurchaseResponse>>();
			A.CallTo(() => decision.Decide(A<PurchaseRequest>._))
				.Returns(PurchaseResponse.Buy(new UnitOption("Tank", UnitCategory.Land, 7000, "Factory"), PurchasePriority.Land, "test"));
			var factory = new DecisionFactory();
			factory.Register(PurchaseDecision.DecisionName, () => decision);

			Assert.AreEqual(0, AIPurchasing.BuyUnits(_ai, _board.Battlefield, factory, _board.Catalog).Count, "too expensive");
			A.CallTo(() => decision.Decide(A<PurchaseRequest>._)).MustHaveHappenedOnceExactly();
		}

		[TestMethod]
		public void Think_MovesUnitsFirst_ThenBuys_AndNewUnitsDontAct()
		{
			// The AI's infantry stands on its factory with a city to capture nearby,
			// and an enemy right next to the factory.
			_board.AddBuilding(BuildingType.Factory, _ai, 4, 4);
			var city = _board.AddBuilding(BuildingType.City, null, 4, 6);
			var infantry = _board.AddUnit("Infantry", _ai, 4, 4);
			var enemy = _board.AddUnit("Infantry", _human, 5, 4);
			_board.AddUnit("Infantry", _human, 8, 8); // outnumbered on land, so the AI buys
			_ai.Money = 1500;

			_ai.Think(_board.Battlefield, _board.Catalog);

			Assert.AreNotEqual(new Point(4, 4), infantry.Position, "the infantry left the factory");
			var bought = _board.Units.Single(u => u.Player == _ai && u != infantry);
			Assert.AreEqual(new Point(4, 4), bought.Position, "then a unit was bought there");
			Assert.IsTrue(bought.Moved);
			Assert.AreEqual(0, _ai.Money);
			Assert.AreSame(_ai, city.Player, "the infantry went to capture the city");
			Assert.AreEqual(100, enemy.Life, "the new unit didn't attack the enemy next to it");
		}

		[TestMethod]
		public void PlayerAI_NeedsADecisionFactory()
		{
			Assert.ThrowsExactly<System.ArgumentNullException>(() => new PlayerAI(2, 2, 0, null));
		}

		// ---- Step 8: the bug from issue #23 ----

		[TestMethod]
		public void Issue23_AnAIWithAFactoryAndMoney_BuysAUnitOnItsTurn()
		{
			// The AI has lost all its units but has a factory and money.
			var ai = new PlayerAI(2, 2, 5000);
			var board = new Board(9, 9, _human, ai);
			board.AddUnit("Infantry", _human, 0, 0);
			board.AddBuilding(BuildingType.Factory, ai, 8, 8);
			var session = board.Session();

			session.EndTurn(); // the human passes; the AI plays and passes back

			Assert.AreEqual(1, session.CurrentPlayerNumber);
			var bought = board.Units.SingleOrDefault(u => u.Player == ai);
			Assert.IsNotNull(bought, "the AI bought a unit");
			Assert.AreEqual("Recon", bought.Type, "it has no unit that can capture (#50): the best one for 5000 + 1000 income");
			Assert.AreEqual(new Point(8, 8), bought.Position);
			Assert.AreEqual(2000, ai.Money);
		}
	}
}
