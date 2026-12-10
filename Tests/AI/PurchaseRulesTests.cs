using static TBS.Tests.AI.PurchaseDataTests;
using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	[TestClass]
	public class PurchaseRulesTests
	{
		private static readonly UnitCounts OneLand = new UnitCounts(1, 0, 0);

		private static PurchaseRule Rule(PurchaseCondition when, PurchasePriority priority) => new PurchaseRule(when, priority, priority.ToString());

		private static readonly PurchaseRule Otherwise = Rule(PurchaseCondition.Always, PurchasePriority.None);

		// ---- Conditions ----

		[TestMethod]
		public void AnEmptyCondition_AlwaysHolds()
		{
			Assert.IsTrue(PurchaseCondition.Always.Holds(Request(0)));
			Assert.IsTrue(new PurchaseCondition().Holds(Request(99000, own: OneLand, enemies: OneLand, enemyCanCapture: true)));
			Assert.AreEqual(PurchaseCondition.Always, new PurchaseCondition());
		}

		[TestMethod]
		public void CanAffordMostExpensive()
		{
			var yes = new PurchaseCondition { CanAffordMostExpensive = true };
			var no = new PurchaseCondition { CanAffordMostExpensive = false };

			Assert.IsTrue(yes.Holds(Request(16000)));
			Assert.IsFalse(no.Holds(Request(16000)));
			Assert.IsFalse(yes.Holds(Request(15999)));
			Assert.IsTrue(no.Holds(Request(15999)));
			Assert.IsFalse(yes.Holds(Request(99000, "Lab")), "the building makes nothing");
			Assert.IsTrue(no.Holds(Request(99000, "Lab")));
		}

		[TestMethod]
		public void HasNoUnits()
		{
			var yes = new PurchaseCondition { HasNoUnits = true };
			var no = new PurchaseCondition { HasNoUnits = false };

			Assert.IsTrue(yes.Holds(Request(0, enemies: OneLand)));
			Assert.IsFalse(no.Holds(Request(0, enemies: OneLand)));
			Assert.IsFalse(yes.Holds(Request(0, own: new UnitCounts(0, 0, 1))));
			Assert.IsTrue(no.Holds(Request(0, own: new UnitCounts(0, 0, 1))));
		}

		[TestMethod]
		public void EnemyCanCapture()
		{
			var yes = new PurchaseCondition { EnemyCanCapture = true };
			var no = new PurchaseCondition { EnemyCanCapture = false };

			Assert.IsTrue(yes.Holds(Request(0, enemyCanCapture: true)));
			Assert.IsFalse(no.Holds(Request(0, enemyCanCapture: true)));
			Assert.IsFalse(yes.Holds(Request(0)));
			Assert.IsTrue(no.Holds(Request(0)));
		}

		[TestMethod]
		public void EnemiesHave()
		{
			var enemies = new UnitCounts(0, 2, 0);

			Assert.IsTrue(new PurchaseCondition { EnemiesHave = UnitCategory.Sea }.Holds(Request(0, enemies: enemies)));
			Assert.IsFalse(new PurchaseCondition { EnemiesHave = UnitCategory.Land }.Holds(Request(0, enemies: enemies)));
			Assert.IsFalse(new PurchaseCondition { EnemiesHave = UnitCategory.Air }.Holds(Request(0, enemies: enemies)));
		}

		[TestMethod]
		public void OutnumberedIn()
		{
			var own = new UnitCounts(2, 1, 0);
			var enemies = new UnitCounts(2, 2, 0);

			Assert.IsFalse(new PurchaseCondition { OutnumberedIn = UnitCategory.Land }.Holds(Request(0, own: own, enemies: enemies)), "equal isn't outnumbered");
			Assert.IsTrue(new PurchaseCondition { OutnumberedIn = UnitCategory.Sea }.Holds(Request(0, own: own, enemies: enemies)));
			Assert.IsFalse(new PurchaseCondition { OutnumberedIn = UnitCategory.Air }.Holds(Request(0, own: own, enemies: enemies)));
		}

		[TestMethod]
		public void EveryPartMustHold()
		{
			var condition = new PurchaseCondition { HasNoUnits = true, EnemiesHave = UnitCategory.Air };

			Assert.IsTrue(condition.Holds(Request(0, enemies: new UnitCounts(0, 0, 1))));
			Assert.IsFalse(condition.Holds(Request(0, own: OneLand, enemies: new UnitCounts(0, 0, 1))));
			Assert.IsFalse(condition.Holds(Request(0, enemies: OneLand)));
		}

		[TestMethod]
		public void UnitCounts_In()
		{
			var counts = new UnitCounts(1, 2, 3);

			Assert.AreEqual(1, counts.In(UnitCategory.Land));
			Assert.AreEqual(2, counts.In(UnitCategory.Sea));
			Assert.AreEqual(3, counts.In(UnitCategory.Air));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => counts.In((UnitCategory)42));
		}

		// ---- Rules ----

		[TestMethod]
		public void TheFirstRuleThatApplies_Wins()
		{
			var rules = new PurchaseRules(new[]
			{
				Rule(new PurchaseCondition { EnemiesHave = UnitCategory.Air }, PurchasePriority.Air),
				Rule(new PurchaseCondition { EnemiesHave = UnitCategory.Sea }, PurchasePriority.Sea),
				Otherwise,
			}, Array.Empty<PurchasePriority>());

			Assert.AreEqual((PurchasePriority.Air, "Air"), rules.Choose(Request(0, enemies: new UnitCounts(0, 1, 1))));
			Assert.AreEqual((PurchasePriority.Sea, "Sea"), rules.Choose(Request(0, enemies: new UnitCounts(0, 1, 0))));
			Assert.AreEqual((PurchasePriority.None, "None"), rules.Choose(Request(0)));
		}

		[TestMethod]
		public void TheBuiltInRules_EndWithNone_AndFallBackToLandThenAny()
		{
			var rules = PurchaseRules.BuiltIn;

			Assert.AreEqual(10, rules.Rules.Count);
			Assert.AreEqual(Otherwise with { Reason = "not outnumbered; saving money" }, rules.Rules[9]);
			CollectionAssert.AreEqual(new[] { PurchasePriority.Land, PurchasePriority.Any }, rules.Fallback.ToList());
		}

		[TestMethod]
		public void Rules_AreRequired()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseRules(null, Array.Empty<PurchasePriority>()));
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseRules(new[] { Otherwise }, null));
			Assert.ThrowsExactly<ArgumentException>(() => new PurchaseRules(Array.Empty<PurchaseRule>(), Array.Empty<PurchasePriority>()));
			Assert.ThrowsExactly<ArgumentException>(() => new PurchaseRules(new PurchaseRule[] { null, Otherwise }, Array.Empty<PurchasePriority>()));
			Assert.ThrowsExactly<ArgumentException>(() => new PurchaseRules(new[] { new PurchaseRule(null, PurchasePriority.Any, "x"), Otherwise }, Array.Empty<PurchasePriority>()));
			Assert.ThrowsExactly<ArgumentException>(() => new PurchaseRules(new[] { new PurchaseRule(PurchaseCondition.Always, PurchasePriority.Any, null) }, Array.Empty<PurchasePriority>()));
		}

		[TestMethod]
		public void TheLastRule_MustAlwaysApply()
		{
			var ex = Assert.ThrowsExactly<ArgumentException>(() => new PurchaseRules(
				new[] { Rule(new PurchaseCondition { HasNoUnits = true }, PurchasePriority.Land) }, Array.Empty<PurchasePriority>()));
			StringAssert.Contains(ex.Message, "The last rule must have no conditions");
		}

		[TestMethod]
		public void None_CantBeAFallback()
		{
			Assert.ThrowsExactly<ArgumentException>(() => new PurchaseRules(new[] { Otherwise }, new[] { PurchasePriority.Land, PurchasePriority.None }));
		}

		// ---- The decision with other rules ----

		[TestMethod]
		public void TheDecision_FollowsItsRules()
		{
			var alwaysSea = new PurchaseRules(new[] { Rule(PurchaseCondition.Always, PurchasePriority.Sea) }, Array.Empty<PurchasePriority>());

			var atPort = new PurchaseDecision(alwaysSea).Decide(Request(9000, "Port", own: OneLand));
			var atFactory = new PurchaseDecision(alwaysSea).Decide(Request(9000, own: OneLand));

			Assert.AreEqual(Gunboat, atPort.Unit);
			Assert.AreEqual("Sea", atPort.Reason);
			Assert.IsFalse(atFactory.HasAction, "no fallback");
			Assert.AreEqual("Sea; nothing affordable at the Factory", atFactory.Reason);
		}

		[TestMethod]
		public void TheDecision_TriesItsFallbackInOrder()
		{
			var rules = new PurchaseRules(new[] { Rule(PurchaseCondition.Always, PurchasePriority.Air) },
				new[] { PurchasePriority.Sea, PurchasePriority.Land });

			var response = new PurchaseDecision(rules).Decide(Request(9000, own: OneLand));

			Assert.AreEqual(Tank, response.Unit);
			Assert.AreEqual("Air; no Air unit here, so Land", response.Reason);
		}

		[TestMethod]
		public void TheDecision_NeedsRules()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseDecision(null));
		}
	}
}
