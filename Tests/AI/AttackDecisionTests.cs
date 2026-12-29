using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	/// <summary>How <see cref="AttackDecision"/> scores attacks in money (#176).</summary>
	[TestClass]
	public class AttackDecisionTests
	{
		private const int Infantry = 1500;
		private const int Tank = 7000;
		private const int WarTank = 16000;
		private const int Missile = 14500;

		private static AttackResponse Decide(params AttackOption[] options) => Decide(AttackSettings.BuiltIn, options);

		private static AttackResponse Decide(AttackSettings settings, params AttackOption[] options) =>
			new AttackDecision(settings).Decide(new AttackRequest(options));

		/// <summary>An attack by a Tank on a healthy enemy that doesn't destroy it.</summary>
		private static AttackOption On(int targetPrice, int dealt, int taken = 0, int targetLife = 100) =>
			new AttackOption(dealt, taken, targetLife, targetPrice, Tank);

		[TestMethod]
		public void TheDefaultDecision_UsesTheBuiltInSettings()
		{
			Assert.AreSame(AttackSettings.BuiltIn, new AttackDecision().Settings);
			Assert.AreEqual(AttackDecision.DecisionName, new AttackDecision().Name);
			Assert.ThrowsExactly<ArgumentNullException>(() => new AttackDecision(null));
			Assert.ThrowsExactly<ArgumentNullException>(() => new AttackDecision().Decide(null));
			Assert.ThrowsExactly<ArgumentNullException>(() => new AttackRequest(null));
		}

		[TestMethod]
		public void TheFactory_HasTheDecision()
		{
			var decision = DecisionFactory.CreateDefault().Create<AttackRequest, AttackResponse>(AttackDecision.DecisionName);

			Assert.AreSame(AttackSettings.BuiltIn, ((AttackDecision)decision).Settings);
		}

		[TestMethod]
		public void NoEnemyInReach_AttacksNothing()
		{
			var response = Decide();

			Assert.IsFalse(response.HasAction);
			Assert.IsNull(response.Choice);
			Assert.AreEqual(0, response.Score);
			Assert.AreEqual("no enemy in reach", response.Reason);
		}

		[TestMethod]
		public void AGoodTrade_IsMade_ScoredInMoney()
		{
			var response = Decide(On(Tank, dealt: 50, taken: 10));

			Assert.IsTrue(response.HasAction);
			Assert.AreEqual(0, response.Choice);
			Assert.AreEqual(50L * Tank - 10L * Tank, response.Score);
			Assert.AreEqual("the best trade", response.Reason);
		}

		[TestMethod]
		public void ABadTrade_IsRefused()
		{
			// 30% of an Infantry (45,000) for 20% of a Tank (140,000).
			var response = Decide(On(Infantry, dealt: 30, taken: 20));

			Assert.IsFalse(response.HasAction);
			Assert.AreEqual("no attack worth making", response.Reason);
		}

		[TestMethod]
		public void AnAttackThatDoesNothing_IsRefused()
		{
			Assert.IsFalse(Decide(On(Tank, dealt: 0)).HasAction, "it gains nothing");
		}

		[TestMethod]
		public void AKill_IsPreferred_ToMoreDamage()
		{
			var scratch = On(Tank, dealt: 60, taken: 20);
			var kill = On(Tank, dealt: 30, targetLife: 30);

			var response = Decide(scratch, kill);

			Assert.AreEqual(1, response.Choice);
			Assert.AreEqual(30L * Tank + 20L * Tank, response.Score, "the bonus is 20% of the target's price");
		}

		[TestMethod]
		public void TheMoreValuableTarget_IsPreferred()
		{
			Assert.AreEqual(1, Decide(On(Infantry, dealt: 50), On(WarTank, dealt: 50)).Choice);
		}

		[TestMethod]
		public void OfEqualAttacks_TheFirstIsChosen()
		{
			Assert.AreEqual(0, Decide(On(Tank, dealt: 40), On(Tank, dealt: 40)).Choice);
		}

		[TestMethod]
		public void AMissile_AttacksATargetWorthHalfItsPrice_ForTheValueItDestroys()
		{
			AttackOption Fire(int price, int dealt = 100) => new AttackOption(dealt, 100, 100, price, Missile) { AttackerDestroyed = true };

			var response = Decide(Fire(Tank), Fire(WarTank));
			Assert.AreEqual(1, response.Choice, "losing the missile isn't counted against it");
			Assert.AreEqual(100L * WarTank, response.Score);

			Assert.IsFalse(Decide(Fire(Infantry)).HasAction, "1,500 is under half of 14,500");
			Assert.IsFalse(Decide(Fire(Tank)).HasAction, "7,000 too");
			Assert.IsTrue(Decide(Fire(7250)).HasAction, "exactly half");
		}

		[TestMethod]
		public void AMissile_NeedsAValueOf1000()
		{
			AttackOption Fire(int price) => new AttackOption(1, 100, 100, price, 1000) { AttackerDestroyed = true };

			Assert.IsFalse(Decide(Fire(999)).HasAction);
			Assert.IsTrue(Decide(Fire(1000)).HasAction);
		}

		[TestMethod]
		public void AnEnemyOnTheHeadquarters_IsAttackedFirst_WhateverItCosts()
		{
			var goodTrade = On(WarTank, dealt: 50);
			var sacrifice = new AttackOption(10, 100, 100, Infantry, WarTank) { TargetOnOwnHeadquarters = true };

			var response = Decide(goodTrade, sacrifice);

			Assert.AreEqual(1, response.Choice);
			Assert.AreEqual(10L * Infantry, response.Score, "the War Tank it loses isn't counted");
			Assert.AreEqual("an enemy is on the headquarters", response.Reason);
		}

		[TestMethod]
		public void AnEnemyOnTheHeadquarters_TheAttackThatDestroysItWins()
		{
			var hurt = new AttackOption(40, 0, 50, Infantry, Tank) { TargetOnOwnHeadquarters = true };
			var destroy = new AttackOption(50, 100, 50, Infantry, Tank) { TargetOnOwnHeadquarters = true };

			Assert.AreEqual(1, Decide(hurt, destroy).Choice);
		}

		[TestMethod]
		public void AnEnemyOnTheHeadquarters_ThatTheUnitCantHurt_DoesntCount()
		{
			var harmless = new AttackOption(0, 0, 100, Infantry, Tank) { TargetOnOwnHeadquarters = true };

			Assert.IsFalse(Decide(harmless).HasAction);
			Assert.AreEqual(1, Decide(harmless, On(Tank, dealt: 40)).Choice, "the AI attacks something else");
		}

		[TestMethod]
		public void DestroyBonus()
		{
			var scratch = On(Tank, dealt: 60, taken: 20);
			var kill = On(Tank, dealt: 30, targetLife: 30);

			Assert.AreEqual(0, Decide(AttackSettings.BuiltIn with { DestroyBonus = 0 }, scratch, kill).Choice, "280,000 beats 210,000 without the bonus");
		}

		[TestMethod]
		public void MinimumGain()
		{
			var attack = On(Tank, dealt: 10); // 10% of 7,000: a gain of 700

			Assert.IsFalse(Decide(AttackSettings.BuiltIn with { MinimumGain = 700 }, attack).HasAction);
			Assert.IsTrue(Decide(AttackSettings.BuiltIn with { MinimumGain = 699 }, attack).HasAction);
			Assert.IsTrue(Decide(AttackSettings.BuiltIn with { MinimumGain = -700 }, On(Tank, dealt: 10, taken: 19)).HasAction, "a loss of 630 is allowed");
			Assert.IsTrue(Decide(AttackSettings.BuiltIn with { MinimumGain = int.MaxValue },
				new AttackOption(10, 100, 100, Infantry, Tank) { TargetOnOwnHeadquarters = true }).HasAction,
				"defending the headquarters needs no minimum");
		}

		[TestMethod]
		public void TheRequest_KeepsTheOptionsInOrder()
		{
			var options = new[] { On(Tank, 10), On(Infantry, 20) };

			CollectionAssert.AreEqual(options, new AttackRequest(options).Options.ToArray());
		}
	}
}
