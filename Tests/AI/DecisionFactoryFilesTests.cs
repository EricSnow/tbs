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
		private const string AlwaysSea = "{ \"rules\": [ { \"buy\": \"Sea\", \"reason\": \"from the file\" } ] }";

		/// <summary>A request the built-in rules answer with None, and "always Sea" with a gunboat.</summary>
		private static PurchaseResponse Decide(DecisionFactory factory) =>
			factory.Create<PurchaseRequest, PurchaseResponse>(PurchaseDecision.DecisionName)
				.Decide(Request(9000, "Port", own: new UnitCounts(1, 0, 0)));

		[TestMethod]
		public void AValidFile_ReplacesTheBuiltInRules()
		{
			var asked = new List<string>();
			var factory = DecisionFactory.CreateFromFiles(name =>
			{
				asked.Add(name);
				return AlwaysSea;
			});

			CollectionAssert.AreEqual(new[] { "Purchase" }, asked);
			Assert.AreEqual(Gunboat, Decide(factory).Unit);
			Assert.AreEqual("from the file", Decide(factory).Reason);
			Assert.AreEqual(0, factory.Problems.Count);
		}

		[TestMethod]
		public void NoFile_MeansTheBuiltInRules_WithoutAProblem()
		{
			var factory = DecisionFactory.CreateFromFiles(name => null);

			Assert.IsFalse(Decide(factory).HasAction);
			Assert.AreEqual("not outnumbered; saving money", Decide(factory).Reason);
			Assert.AreEqual(0, factory.Problems.Count);
		}

		[TestMethod]
		public void AnInvalidFile_MeansTheBuiltInRules_AndAProblem()
		{
			var factory = DecisionFactory.CreateFromFiles(name => "{ \"rules\": [] }");

			Assert.IsFalse(Decide(factory).HasAction);
			Assert.AreEqual("Purchase: \"rules\" is empty: there must be at least one rule. The built-in rules are used instead.", factory.Problems[0]);
			Assert.AreEqual(1, factory.Problems.Count);
		}

		[TestMethod]
		public void AnUnreadableFile_MeansTheBuiltInRules_AndAProblem()
		{
			var locked = DecisionFactory.CreateFromFiles(name => throw new IOException("The file is locked."));
			var forbidden = DecisionFactory.CreateFromFiles(name => throw new UnauthorizedAccessException("Access denied."));

			Assert.IsFalse(Decide(locked).HasAction);
			Assert.AreEqual("Purchase: The file is locked. The built-in rules are used instead.", locked.Problems[0]);
			Assert.AreEqual("Purchase: Access denied. The built-in rules are used instead.", forbidden.Problems[0]);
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
