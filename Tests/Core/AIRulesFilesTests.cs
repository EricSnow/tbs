using System;
using System.IO;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;
using TBS.Core.IO;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class AIRulesFilesTests
	{
		private const string Folder = @"C:\Game\Content\AI";
		private static readonly string PurchaseFile = Path.Combine(Folder, "Purchase.json");
		private IFileSystem _fileSystem;

		[TestInitialize]
		public void SetUp()
		{
			_fileSystem = A.Fake<IFileSystem>();
		}

		/// <summary>The reason the purchase decision gives with no units anywhere (the built-in rules say "no units on either side").</summary>
		private static string Reason(DecisionFactory factory) =>
			factory.Create<PurchaseRequest, PurchaseResponse>(PurchaseDecision.DecisionName)
				.Decide(new PurchaseRequest(0, "Factory", new[] { "Factory" }, Array.Empty<UnitOption>(), UnitCounts.None, UnitCounts.None, false))
				.Reason;

		[TestMethod]
		public void ReadsTheDecisionsFile_LineByLine()
		{
			A.CallTo(() => _fileSystem.FileExists(PurchaseFile)).Returns(true);
			A.CallTo(() => _fileSystem.ReadLines(PurchaseFile)).Returns(new[]
			{
				"{ // a comment ends at the end of its line",
				"  \"rules\": [ { \"buy\": \"Sea\", \"reason\": \"from the file\" } ] }",
			});

			var factory = AIRulesFiles.Load(_fileSystem, Folder);

			Assert.AreEqual("from the file; nothing affordable at the Factory", Reason(factory));
			Assert.AreEqual(0, factory.Problems.Count);
		}

		[TestMethod]
		public void NoFile_MeansTheBuiltInRules()
		{
			A.CallTo(() => _fileSystem.FileExists(PurchaseFile)).Returns(false);

			var factory = AIRulesFiles.Load(_fileSystem, Folder);

			Assert.AreEqual("no units on either side; nothing affordable at the Factory", Reason(factory));
			Assert.AreEqual(0, factory.Problems.Count);
			A.CallTo(() => _fileSystem.ReadLines(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Load_ReadsTheGamesFolder()
		{
			// The tests' folder has no Content/AI, so this is the built-in rules.
			var factory = AIRulesFiles.Load();

			Assert.AreEqual("no units on either side; nothing affordable at the Factory", Reason(factory));
			Assert.AreEqual(0, factory.Problems.Count);
		}

		[TestMethod]
		public void AnInvalidOrUnreadableFile_IsAProblem()
		{
			A.CallTo(() => _fileSystem.FileExists(PurchaseFile)).Returns(true);
			A.CallTo(() => _fileSystem.ReadLines(PurchaseFile)).Throws(new IOException("Locked."));

			var factory = AIRulesFiles.Load(_fileSystem, Folder);

			Assert.AreEqual("no units on either side; nothing affordable at the Factory", Reason(factory));
			Assert.AreEqual("Purchase: Locked. The built-in rules are used instead.", factory.Problems[0]);
		}
	}
}
