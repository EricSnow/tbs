using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	[TestClass]
	public class PurchaseRulesReaderTests
	{
		private const string Otherwise = "{ \"buy\": \"None\" }";

		/// <summary>Rules made of these rule objects, then <see cref="Otherwise"/>.</summary>
		private static string File(params string[] rules) => "{ \"rules\": [" + string.Join(",", rules.Append(Otherwise)) + "] }";

		private static string ErrorIn(string json) => Assert.ThrowsExactly<InvalidDataException>(() => PurchaseRulesReader.Parse(json)).Message;

		[TestMethod]
		public void TheShippedFile_HoldsTheBuiltInRules()
		{
			var shipped = PurchaseRulesReader.Parse(System.IO.File.ReadAllText(Path.Combine(TestData.AIDirectory, "Purchase.json")));

			CollectionAssert.AreEqual(PurchaseRules.BuiltIn.Rules.ToList(), shipped.Rules.ToList());
			CollectionAssert.AreEqual(PurchaseRules.BuiltIn.Fallback.ToList(), shipped.Fallback.ToList());
		}

		[TestMethod]
		public void ReadsEveryCondition()
		{
			var rules = PurchaseRulesReader.Parse(File(
				"{ \"if\": { \"canAffordMostExpensive\": false, \"hasNoUnits\": true, \"enemyCanCapture\": false, \"enemiesHave\": \"Sea\", \"outnumberedIn\": \"Air\" }, \"buy\": \"Air\", \"reason\": \"why\" }"));

			var expected = new PurchaseCondition
			{
				CanAffordMostExpensive = false,
				HasNoUnits = true,
				EnemyCanCapture = false,
				EnemiesHave = UnitCategory.Sea,
				OutnumberedIn = UnitCategory.Air,
			};
			Assert.AreEqual(new PurchaseRule(expected, PurchasePriority.Air, "why"), rules.Rules[0]);
		}

		[TestMethod]
		public void IfAndReason_AreOptional_AndSoIsTheFallback()
		{
			var rules = PurchaseRulesReader.Parse("{ \"rules\": [ { \"buy\": \"land\" } ] }");

			Assert.AreEqual(new PurchaseRule(PurchaseCondition.Always, PurchasePriority.Land, "rule 1"), rules.Rules.Single());
			Assert.AreEqual(0, rules.Fallback.Count);
		}

		[TestMethod]
		public void AllowsComments_TrailingCommas_AndAnyCaseInNames()
		{
			var rules = PurchaseRulesReader.Parse("{ // comment\n \"rules\": [ { \"if\": { \"enemiesHave\": \"sEA\" }, \"buy\": \"AIR\", }, /* more */ { \"buy\": \"none\" }, ], \"fallback\": [ \"any\" ], }");

			Assert.AreEqual(UnitCategory.Sea, rules.Rules[0].When.EnemiesHave);
			Assert.AreEqual(PurchasePriority.Air, rules.Rules[0].Priority);
			Assert.AreEqual(PurchasePriority.Any, rules.Fallback.Single());
		}

		[TestMethod]
		public void NeedsText()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => PurchaseRulesReader.Parse(null));
		}

		[TestMethod]
		public void BadJson()
		{
			StringAssert.StartsWith(ErrorIn("{ \"rules\": [ "), "This isn't valid JSON: ");
			StringAssert.StartsWith(ErrorIn(""), "This isn't valid JSON: ");
		}

		[TestMethod]
		public void TheFile_MustBeAnObjectWithRules()
		{
			Assert.AreEqual("The file must be an object with \"rules\" and \"fallback\".", ErrorIn("[]"));
			Assert.AreEqual("The file has no \"rules\".", ErrorIn("{ \"fallback\": [] }"));
			Assert.AreEqual("The file has an unknown property \"rule\". Use rules or fallback.", ErrorIn("{ \"rule\": [] }"));
			Assert.AreEqual("\"rules\" must be a list.", ErrorIn("{ \"rules\": {} }"));
			Assert.AreEqual("\"rules\" is empty: there must be at least one rule.", ErrorIn("{ \"rules\": [] }"));
		}

		[TestMethod]
		public void TheLastRule_MustHaveNoIf()
		{
			Assert.AreEqual("The last rule (rule 2) must have no \"if\", so that a priority is always chosen.",
				ErrorIn("{ \"rules\": [ " + Otherwise + ", { \"if\": { \"hasNoUnits\": true }, \"buy\": \"Land\" } ] }"));
		}

		[TestMethod]
		public void Rules_MustBeWellFormed()
		{
			Assert.AreEqual("Rule 1 must be an object with \"if\", \"buy\" and \"reason\".", ErrorIn(File("\"Land\"")));
			Assert.AreEqual("Rule 1 has an unknown property \"then\". Use if, buy or reason.", ErrorIn(File("{ \"buy\": \"Land\", \"then\": 1 }")));
			Assert.AreEqual("Rule 1 has no \"buy\".", ErrorIn(File("{ \"reason\": \"x\" }")));
			Assert.AreEqual("Rule 1, \"buy\": \"Tanks\" isn't a priority. Use None, Any, Land, Sea or Air.", ErrorIn(File("{ \"buy\": \"Tanks\" }")));
			Assert.AreEqual("Rule 1, \"buy\": 2 isn't a priority. Use None, Any, Land, Sea or Air.", ErrorIn(File("{ \"buy\": 2 }")), "numbers aren't names");
			Assert.AreEqual("Rule 1, \"reason\" must be text.", ErrorIn(File("{ \"buy\": \"Land\", \"reason\": 3 }")));
		}

		[TestMethod]
		public void Conditions_MustBeWellFormed()
		{
			Assert.AreEqual("Rule 1, \"if\" must be an object of conditions.", ErrorIn(File("{ \"if\": true, \"buy\": \"Land\" }")));
			Assert.AreEqual("Rule 1, \"if\" has an unknown condition \"hasNoUnit\". Use canAffordMostExpensive, hasNoUnits, enemyCanCapture, enemiesHave or outnumberedIn.",
				ErrorIn(File("{ \"if\": { \"hasNoUnit\": true }, \"buy\": \"Land\" }")));
			Assert.AreEqual("Rule 1, \"if\", \"hasNoUnits\" must be true or false, not \"yes\".", ErrorIn(File("{ \"if\": { \"hasNoUnits\": \"yes\" }, \"buy\": \"Land\" }")));
			Assert.AreEqual("Rule 1, \"if\", \"outnumberedIn\": \"Space\" isn't a category. Use Land, Sea or Air.", ErrorIn(File("{ \"if\": { \"outnumberedIn\": \"Space\" }, \"buy\": \"Land\" }")));
		}

		[TestMethod]
		public void TheFallback_MustBeAListOfPrioritiesOtherThanNone()
		{
			Assert.AreEqual("\"fallback\" must be a list.", ErrorIn("{ \"rules\": [ " + Otherwise + " ], \"fallback\": \"Land\" }"));
			Assert.AreEqual("\"fallback\", item 2: \"Lnd\" isn't a priority. Use None, Any, Land, Sea or Air.", ErrorIn("{ \"rules\": [ " + Otherwise + " ], \"fallback\": [ \"Any\", \"Lnd\" ] }"));
			Assert.AreEqual("\"fallback\" can't contain None: it never buys anything.", ErrorIn("{ \"rules\": [ " + Otherwise + " ], \"fallback\": [ \"None\" ] }"));
		}
	}
}
