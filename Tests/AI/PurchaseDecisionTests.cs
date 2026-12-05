using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;
using static TBS.Tests.AI.PurchaseDataTests;

namespace TBS.Tests.AI
{
	[TestClass]
	public class PurchaseDecisionTests
	{
		private static readonly UnitCounts OneLand = new UnitCounts(1, 0, 0);

		private static PurchasePriority Priority(PurchaseRequest request) => PurchaseDecision.ChoosePriority(request).Priority;

		// ---- Part 1: priority ----

		[TestMethod]
		public void AffordingTheMostExpensiveUnit_MeansAny()
		{
			Assert.AreEqual(PurchasePriority.Any, Priority(Request(16000, own: OneLand)));
			Assert.AreEqual(PurchasePriority.Any, Priority(Request(16000)), "before the no-units rules");
			Assert.AreNotEqual(PurchasePriority.Any, Priority(Request(16000, free: new[] { "Factory", "Port" })), "the carrier costs 28000");
		}

		[TestMethod]
		public void NoBuildingsMakeAnything_SkipsTheAnyRule()
		{
			Assert.AreEqual(PurchasePriority.None, Priority(Request(99000, "Lab", own: OneLand)));
		}

		[TestMethod]
		public void NoUnits_AnEnemyCanCapture_MeansLand()
		{
			Assert.AreEqual(PurchasePriority.Land, Priority(Request(5000, enemies: new UnitCounts(0, 0, 3), enemyCanCapture: true)));
		}

		[TestMethod]
		public void NoUnits_EnemyLandUnits_MeansLand()
		{
			Assert.AreEqual(PurchasePriority.Land, Priority(Request(5000, enemies: new UnitCounts(1, 2, 2))));
		}

		[TestMethod]
		public void NoUnits_EnemyAirUnits_MeansAir()
		{
			Assert.AreEqual(PurchasePriority.Air, Priority(Request(5000, enemies: new UnitCounts(0, 2, 1))));
		}

		[TestMethod]
		public void NoUnits_EnemySeaUnits_MeansSea()
		{
			Assert.AreEqual(PurchasePriority.Sea, Priority(Request(5000, enemies: new UnitCounts(0, 1, 0))));
		}

		[TestMethod]
		public void NoUnitsOnEitherSide_StillMeansLand()
		{
			Assert.AreEqual(PurchasePriority.Land, Priority(Request(5000)));
		}

		[TestMethod]
		public void WithUnits_OutnumberedOnLand_MeansLand()
		{
			Assert.AreEqual(PurchasePriority.Land, Priority(Request(5000, own: new UnitCounts(1, 0, 0), enemies: new UnitCounts(2, 5, 5))));
		}

		[TestMethod]
		public void WithUnits_OutnumberedInTheAir_MeansAir()
		{
			Assert.AreEqual(PurchasePriority.Air, Priority(Request(5000, own: new UnitCounts(2, 0, 0), enemies: new UnitCounts(2, 5, 1))));
		}

		[TestMethod]
		public void WithUnits_OutnumberedAtSea_MeansSea()
		{
			Assert.AreEqual(PurchasePriority.Sea, Priority(Request(5000, own: new UnitCounts(2, 0, 1), enemies: new UnitCounts(2, 1, 1))));
		}

		[TestMethod]
		public void WithUnits_NotOutnumbered_MeansNone()
		{
			Assert.AreEqual(PurchasePriority.None, Priority(Request(5000, own: new UnitCounts(2, 1, 1), enemies: new UnitCounts(2, 1, 1), enemyCanCapture: true)));
		}

		[TestMethod]
		public void ChoosePriority_GivesAReason()
		{
			Assert.AreEqual("outnumbered on land", PurchaseDecision.ChoosePriority(Request(5000, own: OneLand, enemies: new UnitCounts(2, 0, 0))).Reason);
		}

		// ---- Part 2: choice ----

		[TestMethod]
		public void Buys_TheMostExpensiveAffordableUnitOfThePriority()
		{
			var response = new PurchaseDecision().Decide(Request(9000, own: OneLand, enemies: new UnitCounts(3, 0, 0)));

			Assert.IsTrue(response.HasAction);
			Assert.AreEqual(Tank, response.Unit);
			Assert.AreEqual(PurchasePriority.Land, response.Priority);
			Assert.AreEqual("outnumbered on land", response.Reason);
		}

		[TestMethod]
		public void Any_BuysTheMostExpensiveUnitHere()
		{
			var response = new PurchaseDecision().Decide(Request(30000, "Port", free: new[] { "Port", "Factory" }, own: OneLand));

			Assert.AreEqual(Carrier, response.Unit);
			Assert.AreEqual(PurchasePriority.Any, response.Priority);
		}

		[TestMethod]
		public void None_BuysNothing()
		{
			var response = new PurchaseDecision().Decide(Request(9000, own: OneLand, enemies: OneLand));

			Assert.IsFalse(response.HasAction);
			Assert.IsNull(response.Unit);
			Assert.AreEqual(PurchasePriority.None, response.Priority);
		}

		[TestMethod]
		public void APriorityThisBuildingCantMake_FallsBackToLand()
		{
			// Outnumbered in the air, but this is a factory.
			var response = new PurchaseDecision().Decide(Request(9000, own: OneLand, enemies: new UnitCounts(1, 0, 2)));

			Assert.AreEqual(Tank, response.Unit);
			Assert.AreEqual(PurchasePriority.Air, response.Priority, "the response keeps the chosen priority");
			Assert.AreEqual("outnumbered in the air; no Air unit here, so Land", response.Reason);
		}

		[TestMethod]
		public void ThenToAny()
		{
			// Outnumbered on land, but this is a port.
			var response = new PurchaseDecision().Decide(Request(9000, "Port", own: OneLand, enemies: new UnitCounts(2, 0, 0)));

			Assert.AreEqual(Gunboat, response.Unit);
			Assert.AreEqual("outnumbered on land; no Land unit here, so Any", response.Reason);
		}

		[TestMethod]
		public void NothingAffordable_BuysNothing()
		{
			var response = new PurchaseDecision().Decide(Request(1000, enemies: new UnitCounts(2, 0, 0)));

			Assert.IsFalse(response.HasAction);
			Assert.AreEqual(PurchasePriority.Land, response.Priority);
			Assert.AreEqual("no units, and the enemies have land units; nothing affordable at the Factory", response.Reason);
		}

		/// <summary>What the decision buys at a factory for 7000 from two units of that price.</summary>
		private static UnitOption Pick(UnitOption first, UnitOption second)
		{
			var request = new PurchaseRequest(7000, "Factory", new[] { "Factory" }, new[] { first, second },
				OneLand, new UnitCounts(2, 0, 0), false);
			return new PurchaseDecision().Decide(request).Unit;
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
