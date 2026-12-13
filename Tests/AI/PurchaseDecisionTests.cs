using static TBS.Tests.AI.PurchaseDataTests;
using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	[TestClass]
	public class PurchaseDecisionTests
	{
		private static readonly UnitCounts OneLand = new UnitCounts(1, 0, 0);

		private static PurchaseResponse Decide(PurchaseRequest request) => new PurchaseDecision().Decide(request);

		private static string[] Plan(PurchaseRequest request) =>
			PurchaseDecision.Plan(request, PurchaseSettings.BuiltIn).Select(step => step.Grouping + " " + step.Wanted).ToArray();

		// ---- The most expensive unit ----

		[TestMethod]
		public void AffordingTheMostExpensiveUnit_BuysIt()
		{
			var response = Decide(Request(16000, own: OneLand));
			Assert.AreEqual(WarTank, response.Unit);
			Assert.AreEqual(PurchasePriority.Any, response.Priority);
			Assert.AreEqual("can afford the most expensive unit", response.Reason);

			Assert.AreEqual(Carrier, Decide(Request(30000, free: new[] { "Factory", "Port" }, own: OneLand)).Unit, "at any free building");
			Assert.IsFalse(Decide(Request(16000, free: new[] { "Factory", "Port" }, own: OneLand)).HasAction, "the carrier costs 28000");
		}

		[TestMethod]
		public void NoBuildingsMakeAnything_SkipsTheAnyRule()
		{
			var response = Decide(Request(99000, "Lab", own: OneLand));

			Assert.IsFalse(response.HasAction);
			Assert.AreEqual(PurchasePriority.None, response.Priority);
		}

		// ---- The plan: which groupings want units, in which order ----

		[TestMethod]
		public void Plan_TheGroupingsThatWantUnits_MostWantedFirst()
		{
			// Air: 0 against 3, so 4 to outnumber; sea: 0 against 1, so 1 to draw level.
			CollectionAssert.AreEqual(new[] { "Air 4", "Sea 1" }, Plan(Request(5000, own: new UnitCounts(2, 0, 0), enemies: new UnitCounts(2, 1, 3))));
		}

		[TestMethod]
		public void Plan_TiesGoLandAirSea()
		{
			CollectionAssert.AreEqual(new[] { "Land 1", "Air 1", "Sea 1" }, Plan(Request(5000, own: new UnitCounts(1, 1, 1), enemies: new UnitCounts(2, 2, 2))));
		}

		[TestMethod]
		public void Plan_NotOutnumbered_IsEmpty_AndTheAISaves()
		{
			var request = Request(9000, own: new UnitCounts(2, 1, 1), enemies: new UnitCounts(2, 1, 1), enemyCanCapture: true);

			Assert.AreEqual(0, PurchaseDecision.Plan(request, PurchaseSettings.BuiltIn).Count);
			var response = Decide(request);
			Assert.IsFalse(response.HasAction);
			Assert.IsNull(response.Unit);
			Assert.AreEqual(PurchasePriority.None, response.Priority);
			Assert.AreEqual("not outnumbered; saving money", response.Reason);
		}

		[TestMethod]
		public void Plan_NoUnits_AnEnemyCanCapture_PutsLandFirst()
		{
			var request = Request(5000, enemies: new UnitCounts(0, 0, 3), enemyCanCapture: true);

			CollectionAssert.AreEqual(new[] { "Land 1", "Air 4" }, Plan(request));
			Assert.AreEqual("no units, and an enemy can capture the headquarters", PurchaseDecision.Plan(request, PurchaseSettings.BuiltIn)[0].Why);
			Assert.AreEqual("Land 3", Plan(Request(5000, enemies: new UnitCounts(2, 0, 0), enemyCanCapture: true))[0], "keeps the land target");
		}

		[TestMethod]
		public void Plan_NoUnitsOnEitherSide_OneLandUnit()
		{
			var request = Request(5000);

			CollectionAssert.AreEqual(new[] { "Land 1" }, Plan(request));
			Assert.AreEqual(Infantry, Decide(request).Unit);
			Assert.AreEqual("no units on either side", Decide(request).Reason);
		}

		// ---- Buying for a grouping ----

		[TestMethod]
		public void OutnumberedByOne_BuysTheBestAffordableUnit()
		{
			var response = Decide(Request(9000, own: OneLand, enemies: new UnitCounts(2, 0, 0)));

			Assert.AreEqual(Tank, response.Unit);
			Assert.AreEqual(PurchasePriority.Land, response.Priority);
			Assert.AreEqual("outnumbered on land (1 against 2)", response.Reason);
		}

		[TestMethod]
		public void OutnumberedAtSea_BuysAtThePort_NotAtTheFactory()
		{
			var response = Decide(Request(20000, free: new[] { "Factory", "Port" }, own: new UnitCounts(2, 0, 0), enemies: new UnitCounts(2, 1, 0)));

			Assert.AreEqual(Gunboat, response.Unit, "the best ship for 20000; the money isn't spent at the factory first");
			Assert.AreEqual(PurchasePriority.Sea, response.Priority);
		}

		[TestMethod]
		public void OutnumberedByTwoOrMore_SharesTheMoney()
		{
			// 2 against 6 on land: 5 more to outnumber, but only 2 free factories, so 6000 each.
			// The War Tank (16000) keeps the "most expensive unit" rule out of the way.
			var options = new[] { Infantry, Artillery, Tank, MediumTank, WarTank };
			var free = new[] { "Factory", "Factory" };
			var first = Decide(Request(12000, free: free, own: new UnitCounts(2, 0, 0), enemies: new UnitCounts(6, 0, 0), options: options));
			Assert.AreEqual(Artillery, first.Unit);
			Assert.AreEqual("outnumbered on land (2 against 6); aiming for 7", first.Reason);

			// After buying it: 6000 left for the last free factory.
			var second = Decide(Request(6000, own: new UnitCounts(3, 0, 0), enemies: new UnitCounts(6, 0, 0), options: options,
				bought: new UnitCounts(1, 0, 0)));
			Assert.AreEqual(Artillery, second.Unit);

			Assert.AreEqual(MediumTank, Decide(Request(12000, free: free, own: new UnitCounts(5, 0, 0), enemies: new UnitCounts(6, 0, 0), options: options)).Unit,
				"outnumbered by one: the best unit");
		}

		// ---- Groupings no free building makes ----

		[TestMethod]
		public void AGroupingNoFreeBuildingMakes_FallsBackToLand()
		{
			// Outnumbered in the air, but the only free building is a factory.
			var response = Decide(Request(9000, own: OneLand, enemies: new UnitCounts(1, 0, 1)));

			Assert.AreEqual(Tank, response.Unit);
			Assert.AreEqual(PurchasePriority.Air, response.Priority, "the response keeps the grouping that wanted units");
			Assert.AreEqual("outnumbered in the air (0 against 1); no free building makes Air units, so Land", response.Reason);
		}

		[TestMethod]
		public void ThenToAny()
		{
			var response = Decide(Request(9000, "Port", own: OneLand, enemies: new UnitCounts(2, 0, 0)));

			Assert.AreEqual(Gunboat, response.Unit);
			Assert.AreEqual("outnumbered on land (1 against 2); no free building makes Land units, so Any", response.Reason);
		}

		[TestMethod]
		public void NoFallback_WhileAnotherOutnumberedGroupingCanBuy()
		{
			// Air wants 3 but can't be made here; land wants 1 and can.
			var response = Decide(Request(9000, own: OneLand, enemies: new UnitCounts(2, 0, 2)));

			Assert.AreEqual(Tank, response.Unit);
			Assert.AreEqual(PurchasePriority.Land, response.Priority);
			Assert.AreEqual("outnumbered on land (1 against 2)", response.Reason);
		}

		[TestMethod]
		public void NothingAffordable_BuysNothing()
		{
			var response = Decide(Request(1000, enemies: new UnitCounts(2, 0, 0)));

			Assert.IsFalse(response.HasAction);
			Assert.AreEqual(PurchasePriority.Land, response.Priority);
			Assert.AreEqual("outnumbered on land (0 against 2); aiming for 3; nothing affordable", response.Reason);

			Assert.IsFalse(Decide(Request(1000, "Port", own: OneLand, enemies: new UnitCounts(2, 0, 0))).HasAction, "no fallback affordable either");
		}

		// ---- Units of the same price ----

		/// <summary>What the decision buys at a factory for 7000 from two units of that price.</summary>
		private static UnitOption Pick(UnitOption first, UnitOption second)
		{
			var request = new PurchaseRequest(7000, new[] { "Factory" }, new[] { first, second },
				OneLand, new[] { new UnitCounts(2, 0, 0) }, false);
			return Decide(request).Unit;
		}

		private static UnitOption At7000(string type, double attack, double toughness, int movement) =>
			new UnitOption(type, UnitCategory.Land, 7000, "Factory") { Attack = attack, Toughness = toughness, Movement = movement };

		[TestMethod]
		public void EqualPrices_HighestAttackFirst()
		{
			var strong = At7000("Zebra", 50, 1, 1);
			var weak = At7000("Alpha", 40, 9, 9);

			Assert.AreSame(strong, Pick(weak, strong));
			Assert.AreSame(strong, Pick(strong, weak));
		}

		[TestMethod]
		public void EqualPricesAndAttack_TheToughestFirst()
		{
			var tough = At7000("Zebra", 50, 2, 1);
			var fragile = At7000("Alpha", 50, 1, 9);

			Assert.AreSame(tough, Pick(fragile, tough));
		}

		[TestMethod]
		public void EqualPricesAttackAndToughness_TheFastestFirst()
		{
			var fast = At7000("Zebra", 50, 2, 6);
			var slow = At7000("Alpha", 50, 2, 5);

			Assert.AreSame(fast, Pick(slow, fast));
		}

		[TestMethod]
		public void AllEqual_ByName()
		{
			var a = At7000("Alpha", 50, 2, 6);
			var z = At7000("Zebra", 50, 2, 6);

			Assert.AreSame(a, Pick(z, a));
		}

		[TestMethod]
		public void TieBreaks_NeverBeatAHigherPrice()
		{
			var cheapButStrong = new UnitOption("Strong", UnitCategory.Land, 6000, "Factory") { Attack = 99, Toughness = 9, Movement = 9 };
			var dearButWeak = At7000("Weak", 1, 1, 1);

			Assert.AreSame(dearButWeak, Pick(cheapButStrong, dearButWeak));
		}

		[TestMethod]
		public void Decide_NeedsARequest()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseDecision().Decide(null));
		}

		[TestMethod]
		public void TheDefaultFactory_CreatesThePurchaseDecision()
		{
			var decision = DecisionFactory.CreateDefault().Create<PurchaseRequest, PurchaseResponse>(PurchaseDecision.DecisionName);

			Assert.IsInstanceOfType<PurchaseDecision>(decision);
			Assert.AreEqual("Purchase", decision.Name);
		}
	}
}
