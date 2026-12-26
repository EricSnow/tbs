using System;
using System.IO;
using System.Linq;
using FakeItEasy;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;
using TBS.Core.IO;
using TBS.Core.Localization;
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

		private const string BuiltIn = "outnumbered in the air (0 against 2); aiming for 3; nothing affordable";

		/// <summary>
		/// The reason the purchase decision gives when it is 0 against 2 in the air and
		/// can buy nothing. The built-in settings aim to get ahead when behind by 2.
		/// </summary>
		private static string Reason(DecisionFactory factory) =>
			factory.Create<PurchaseRequest, PurchaseResponse>(PurchaseDecision.DecisionName)
				.Decide(new PurchaseRequest(0, new[] { "Factory" }, Array.Empty<UnitOption>(), new UnitCounts(1, 0, 0),
					new[] { new UnitCounts(1, 0, 2) }, false))
				.Reason;

		[TestMethod]
		public void ReadsTheDecisionsFile_LineByLine()
		{
			A.CallTo(() => _fileSystem.FileExists(PurchaseFile)).Returns(true);
			A.CallTo(() => _fileSystem.ReadLines(PurchaseFile)).Returns(new[]
			{
				"{ // a comment ends at the end of its line",
				"  \"getAheadWhenBehindBy\": 3 }",
			});

			var factory = AIRulesFiles.Load(_fileSystem, Folder);

			Assert.AreEqual("outnumbered in the air (0 against 2); nothing affordable", Reason(factory), "only aims to get ahead when behind by 3");
			Assert.AreEqual(0, factory.Problems.Count);
		}

		[TestMethod]
		public void ReadsTheAttackFile()
		{
			var attackFile = Path.Combine(Folder, "Attack.json");
			A.CallTo(() => _fileSystem.FileExists(attackFile)).Returns(true);
			A.CallTo(() => _fileSystem.ReadLines(attackFile)).Returns(new[] { "{ \"minimumGain\": 250 }" });

			var factory = AIRulesFiles.Load(_fileSystem, Folder);

			var decision = (AttackDecision)factory.Create<AttackRequest, AttackResponse>(AttackDecision.DecisionName);
			Assert.AreEqual(250, decision.Settings.MinimumGain);
			Assert.AreEqual(0, factory.Problems.Count);
		}

		[TestMethod]
		public void NoFile_MeansTheBuiltInSettings()
		{
			A.CallTo(() => _fileSystem.FileExists(PurchaseFile)).Returns(false);

			var factory = AIRulesFiles.Load(_fileSystem, Folder);

			Assert.AreEqual(BuiltIn, Reason(factory));
			Assert.AreEqual(0, factory.Problems.Count);
			A.CallTo(() => _fileSystem.ReadLines(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Load_ReadsTheGamesFolder()
		{
			// The tests' folder has no Content/AI, so this is the built-in settings.
			var factory = AIRulesFiles.Load();

			Assert.AreEqual(BuiltIn, Reason(factory));
			Assert.AreEqual(0, factory.Problems.Count);
		}

		[TestMethod]
		public void Load_GivesTheDecisionsTheGamesLogging()
		{
			var log = new ListLogger<PurchaseDecision>();
			var logging = A.Fake<ILoggerFactory>();
			A.CallTo(() => logging.CreateLogger(typeof(PurchaseDecision).FullName)).Returns(log);

			Reason(AIRulesFiles.Load(_fileSystem, Folder, logging));

			Assert.AreEqual(LogLevel.Debug, log.Entries.Single().Level);
			StringAssert.Contains(log.Entries[0].Message, BuiltIn);
		}

		[TestMethod]
		public void AnInvalidOrUnreadableFile_IsAProblem()
		{
			A.CallTo(() => _fileSystem.FileExists(PurchaseFile)).Returns(true);
			A.CallTo(() => _fileSystem.ReadLines(PurchaseFile)).Throws(new IOException("Locked."));

			var factory = AIRulesFiles.Load(_fileSystem, Folder);

			Assert.AreEqual(BuiltIn, Reason(factory));
			Assert.AreEqual("Purchase: Locked. The built-in settings are used instead.", factory.Problems[0]);
		}

		[TestMethod]
		public void ProblemsMessage_ListsEachProblemUnderAHeading()
		{
			A.CallTo(() => _fileSystem.FileExists(PurchaseFile)).Returns(true);
			A.CallTo(() => _fileSystem.ReadLines(PurchaseFile)).Returns(new[] { "{ \"shareMoney\": 1 }" });

			var message = AIRulesFiles.ProblemsMessage(AIRulesFiles.Load(_fileSystem, Folder));

			Assert.AreEqual(string.Format(Strings.Error_AISettings,
				"Purchase: \"shareMoney\" must be true or false, not 1. The built-in settings are used instead."), message);
		}

		[TestMethod]
		public void ProblemsMessage_NoProblems_IsNull()
		{
			Assert.IsNull(AIRulesFiles.ProblemsMessage(DecisionFactory.CreateDefault()));
		}
	}
}
