using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	/// <summary>When <see cref="ServiceDecision"/> sends a unit back for repairs and ammo (#201).</summary>
	[TestClass]
	public class ServiceDecisionTests
	{
		private static ServiceResponse Decide(int life, bool outOfAmmo = false, int goBackAtLife = 30) =>
			new ServiceDecision(new ServiceSettings { GoBackAtLife = goBackAtLife }).Decide(new ServiceRequest(life, outOfAmmo));

		[TestMethod]
		public void TheDefaultDecision_UsesTheBuiltInSettings()
		{
			Assert.AreSame(ServiceSettings.BuiltIn, new ServiceDecision().Settings);
			Assert.AreEqual(30, ServiceSettings.BuiltIn.GoBackAtLife);
			Assert.AreEqual(ServiceDecision.DecisionName, new ServiceDecision().Name);
			Assert.ThrowsExactly<ArgumentNullException>(() => new ServiceDecision(null));
			Assert.ThrowsExactly<ArgumentNullException>(() => new ServiceDecision().Decide(null));
		}

		[TestMethod]
		public void TheFactory_HasTheDecision()
		{
			var decision = DecisionFactory.CreateDefault().Create<ServiceRequest, ServiceResponse>(ServiceDecision.DecisionName);

			Assert.AreSame(ServiceSettings.BuiltIn, ((ServiceDecision)decision).Settings);
		}

		[TestMethod]
		public void AUnitAtTheSettingsLife_GoesBack()
		{
			var response = Decide(30);

			Assert.IsTrue(response.GoBack);
			Assert.IsTrue(response.HasAction);
			Assert.AreEqual("badly damaged", response.Reason);
		}

		[TestMethod]
		public void AUnitAboveIt_StaysToFight()
		{
			var response = Decide(31);

			Assert.IsFalse(response.GoBack);
			Assert.AreEqual("fit to fight", response.Reason);
		}

		[TestMethod]
		public void AUnitOutOfAmmo_GoesBack_HoweverHealthy()
		{
			var response = Decide(100, outOfAmmo: true);

			Assert.IsTrue(response.GoBack);
			Assert.AreEqual("out of ammo", response.Reason);
		}

		[TestMethod]
		public void TheSetting_ChangesTheLife()
		{
			Assert.IsTrue(Decide(50, goBackAtLife: 50).GoBack);
			Assert.IsFalse(Decide(1, goBackAtLife: 0).GoBack, "0 sends units back only for ammo");
			Assert.IsTrue(Decide(1, outOfAmmo: true, goBackAtLife: 0).GoBack);
			Assert.IsTrue(Decide(100, goBackAtLife: 100).GoBack);
		}
	}
}
