using static TBS.Tests.AI.PurchaseDataTests;
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	[TestClass]
	public class DecisionFactoryFilesTests
	{
		/// <summary>
		/// What the purchase decision buys at a factory for 16000 when it isn't
		/// outnumbered: the built-in settings buy the most expensive unit.
		/// </summary>
		private static PurchaseResponse Decide(DecisionFactory factory) =>
			factory.Create<PurchaseRequest, PurchaseResponse>(PurchaseDecision.DecisionName)
				.Decide(Request(16000, own: new UnitCounts(1, 0, 0)));

		[TestMethod]
		public void AValidFile_ReplacesTheBuiltInSettings()
		{
			var asked = new List<string>();
			var factory = DecisionFactory.CreateFromFiles(name =>
			{
				asked.Add(name);
				return "{ \"buyMostExpensiveWhenAffordable\": false }";
			});

			CollectionAssert.AreEqual(new[] { "Purchase" }, asked);
			Assert.IsFalse(Decide(factory).HasAction, "saves its money instead");
			Assert.AreEqual(0, factory.Problems.Count);
		}

		[TestMethod]
		public void NoFile_MeansTheBuiltInSettings_WithoutAProblem()
		{
			var factory = DecisionFactory.CreateFromFiles(name => null);

			Assert.AreEqual(WarTank, Decide(factory).Unit);
			Assert.AreEqual(0, factory.Problems.Count);
		}

		[TestMethod]
		public void AnInvalidFile_MeansTheBuiltInSettings_AndAProblem()
		{
			var factory = DecisionFactory.CreateFromFiles(name => "{ \"getAheadBy\": -1 }");

			Assert.AreEqual(WarTank, Decide(factory).Unit);
			Assert.AreEqual("Purchase: \"getAheadBy\" must be a whole number from 0 to 99, not -1. The built-in settings are used instead.", factory.Problems[0]);
			Assert.AreEqual(1, factory.Problems.Count);
		}

		[TestMethod]
		public void AnUnreadableFile_MeansTheBuiltInSettings_AndAProblem()
		{
			var locked = DecisionFactory.CreateFromFiles(name => throw new IOException("The file is locked."));
			var forbidden = DecisionFactory.CreateFromFiles(name => throw new UnauthorizedAccessException("Access denied."));

			Assert.AreEqual(WarTank, Decide(locked).Unit);
			Assert.AreEqual("Purchase: The file is locked. The built-in settings are used instead.", locked.Problems[0]);
			Assert.AreEqual("Purchase: Access denied. The built-in settings are used instead.", forbidden.Problems[0]);
		}

		[TestMethod]
		public void OtherErrors_AreNotHidden()
		{
			Assert.ThrowsExactly<InvalidOperationException>(() => DecisionFactory.CreateFromFiles(name => throw new InvalidOperationException()));
		}

		[TestMethod]
		public void CreateFromFiles_NeedsAReader()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => DecisionFactory.CreateFromFiles(null));
		}

		[TestMethod]
		public void TheDefaultFactory_HasNoProblems()
		{
			Assert.AreEqual(0, DecisionFactory.CreateDefault().Problems.Count);
		}
	}
}
