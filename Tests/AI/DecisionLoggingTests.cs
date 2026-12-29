using static TBS.Tests.AI.PurchaseDataTests;
using System;
using System.Linq;
using FakeItEasy;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	/// <summary>The AI's decisions are logged at Debug level (#88).</summary>
	[TestClass]
	public class DecisionLoggingTests
	{
		/// <summary>A factory whose decisions log to <paramref name="log"/>.</summary>
		private static ILoggerFactory LoggingTo(ILogger log)
		{
			var logging = A.Fake<ILoggerFactory>();
			A.CallTo(() => logging.CreateLogger(typeof(PurchaseDecision).FullName)).Returns(log);
			return logging;
		}

		private static PurchaseResponse Decide(DecisionFactory factory, PurchaseRequest request) =>
			factory.Create<PurchaseRequest, PurchaseResponse>(PurchaseDecision.DecisionName).Decide(request);

		[TestMethod]
		public void APurchase_IsLoggedAtDebug_WithWhatItWasBasedOn()
		{
			var log = new ListLogger<PurchaseDecision>();

			new PurchaseDecision(PurchaseSettings.BuiltIn, log).Decide(
				Request(16000, own: new UnitCounts(1, 0, 0), enemies: new UnitCounts(0, 2, 1),
					captureUnits: 1, capturableBuildings: 3, bought: new UnitCounts(0, 0, 1)));

			Assert.AreEqual(1, log.Entries.Count);
			Assert.AreEqual(LogLevel.Debug, log.Entries[0].Level);
			Assert.AreEqual("Purchase: buy War Tank at a Factory (can afford the most expensive unit). Money 16000; "
				+ "free buildings: Factory; own units: 1 land, 0 sea, 0 air; strongest enemy: 0 land, 2 sea, 1 air; "
				+ "bought this turn: 0 land, 0 sea, 1 air; units that can capture: 1 for 3 buildings to capture.",
				log.Entries[0].Message);
		}

		[TestMethod]
		public void BuyingNothing_IsLoggedToo()
		{
			var log = new ListLogger<PurchaseDecision>();

			var response = new PurchaseDecision(PurchaseSettings.BuiltIn, log).Decide(
				Request(1000, free: Array.Empty<string>(), own: new UnitCounts(1, 0, 0)));

			Assert.IsFalse(response.HasAction);
			StringAssert.StartsWith(log.Entries.Single().Message, "Purchase: buy nothing (not outnumbered; saving money). Money 1000; free buildings: none;");
		}

		[TestMethod]
		public void NothingIsLogged_WhenDebugIsOff()
		{
			var log = A.Fake<ILogger<PurchaseDecision>>();
			A.CallTo(() => log.IsEnabled(A<LogLevel>._)).Returns(false);

			var response = new PurchaseDecision(PurchaseSettings.BuiltIn, log).Decide(Request(16000));

			Assert.AreEqual(WarTank, response.Unit, "the decision is the same");
			A.CallTo(log).Where(call => call.Method.Name == nameof(ILogger.Log)).MustNotHaveHappened();
		}

		[TestMethod]
		public void WithoutALogger_TheDecisionIsTheSame()
		{
			Assert.AreEqual(WarTank, new PurchaseDecision(PurchaseSettings.BuiltIn, null).Decide(Request(16000)).Unit);
		}

		[TestMethod]
		public void TheDefaultFactory_GivesDecisionsItsLogging()
		{
			var log = new ListLogger<PurchaseDecision>();

			Decide(DecisionFactory.CreateDefault(LoggingTo(log)), Request(16000));

			StringAssert.StartsWith(log.Entries.Single().Message, "Purchase: buy War Tank at a Factory");
		}

		[TestMethod]
		public void AFactoryFromFiles_GivesDecisionsItsLogging_WithTheFilesSettings()
		{
			var log = new ListLogger<PurchaseDecision>();
			var factory = DecisionFactory.CreateFromFiles(name => name == "Purchase" ? "{ \"buyMostExpensiveWhenAffordable\": false }" : null, LoggingTo(log));

			Decide(factory, Request(16000, own: new UnitCounts(1, 0, 0)));

			StringAssert.StartsWith(log.Entries.Single().Message, "Purchase: buy nothing (not outnumbered; saving money)");
		}
	}
}
