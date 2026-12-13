using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	[TestClass]
	public class PurchaseSettingsReaderTests
	{
		private static PurchaseSettings Parse(string json) => PurchaseSettingsReader.Parse(json);

		private static string ErrorIn(string json) => Assert.ThrowsExactly<InvalidDataException>(() => Parse(json)).Message;

		private static void AssertSame(PurchaseSettings expected, PurchaseSettings actual)
		{
			Assert.AreEqual(expected.BuyCaptureUnits, actual.BuyCaptureUnits);
			Assert.AreEqual(expected.BuyMostExpensiveWhenAffordable, actual.BuyMostExpensiveWhenAffordable);
			Assert.AreEqual(expected.GetAheadWhenBehindBy, actual.GetAheadWhenBehindBy);
			Assert.AreEqual(expected.GetAheadBy, actual.GetAheadBy);
			Assert.AreEqual(expected.ShareMoney, actual.ShareMoney);
			CollectionAssert.AreEqual(expected.TieOrder.ToList(), actual.TieOrder.ToList());
			CollectionAssert.AreEqual(expected.Fallback.ToList(), actual.Fallback.ToList());
		}

		[TestMethod]
		public void TheShippedFile_HoldsTheBuiltInSettings()
		{
			AssertSame(PurchaseSettings.BuiltIn, Parse(File.ReadAllText(Path.Combine(TestData.AIDirectory, "Purchase.json"))));
		}

		[TestMethod]
		public void AnEmptyObject_KeepsEveryBuiltInValue()
		{
			AssertSame(PurchaseSettings.BuiltIn, Parse("{ }"));
		}

		[TestMethod]
		public void ReadsEverySetting()
		{
			var settings = Parse(@"{
				// comments and trailing commas are fine
				""buyCaptureUnits"": false,
				""buyMostExpensiveWhenAffordable"": false,
				""getAheadWhenBehindBy"": 3,
				""getAheadBy"": 0,
				""shareMoney"": false,
				""tieOrder"": [ ""sea"", ""LAND"", ""Air"" ],
				""fallback"": [ ""Any"" ],
			}");

			Assert.IsFalse(settings.BuyCaptureUnits);
			Assert.IsFalse(settings.BuyMostExpensiveWhenAffordable);
			Assert.AreEqual(3, settings.GetAheadWhenBehindBy);
			Assert.AreEqual(0, settings.GetAheadBy);
			Assert.IsFalse(settings.ShareMoney);
			CollectionAssert.AreEqual(new[] { UnitCategory.Sea, UnitCategory.Land, UnitCategory.Air }, settings.TieOrder.ToList(), "names ignore case");
			CollectionAssert.AreEqual(new[] { PurchasePriority.Any }, settings.Fallback.ToList());
		}

		[TestMethod]
		public void AnEmptyFallback_IsAllowed()
		{
			Assert.AreEqual(0, Parse("{ \"fallback\": [] }").Fallback.Count);
		}

		[TestMethod]
		public void NotJson()
		{
			StringAssert.StartsWith(ErrorIn("{ \"getAheadBy\": "), "This isn't valid JSON: ");
		}

		[TestMethod]
		public void NotAnObject()
		{
			Assert.AreEqual("The file must be an object, such as { \"getAheadBy\": 1 }.", ErrorIn("[ 1 ]"));
		}

		[TestMethod]
		public void UnknownSetting_SaysWhichAndWhatToUse()
		{
			Assert.AreEqual("The file has an unknown setting \"getAheadby\". Use buyCaptureUnits, buyMostExpensiveWhenAffordable, "
				+ "getAheadWhenBehindBy, getAheadBy, shareMoney, tieOrder or fallback.", ErrorIn("{ \"getAheadby\": 1 }"), "names are case-sensitive");
			StringAssert.Contains(ErrorIn("{ \"rules\": [] }"), "unknown setting \"rules\"", "the old rule format");
		}

		[TestMethod]
		public void Bools()
		{
			Assert.AreEqual("\"shareMoney\" must be true or false, not \"yes\".", ErrorIn("{ \"shareMoney\": \"yes\" }"));
			Assert.AreEqual("\"buyCaptureUnits\" must be true or false, not 1.", ErrorIn("{ \"buyCaptureUnits\": 1 }"));
		}

		[TestMethod]
		public void Numbers()
		{
			Assert.AreEqual("\"getAheadWhenBehindBy\" must be a whole number from 1 to 99, not 0.", ErrorIn("{ \"getAheadWhenBehindBy\": 0 }"));
			Assert.AreEqual("\"getAheadBy\" must be a whole number from 0 to 99, not 100.", ErrorIn("{ \"getAheadBy\": 100 }"));
			Assert.AreEqual("\"getAheadBy\" must be a whole number from 0 to 99, not 1.5.", ErrorIn("{ \"getAheadBy\": 1.5 }"));
			Assert.AreEqual("\"getAheadBy\" must be a whole number from 0 to 99, not \"1\".", ErrorIn("{ \"getAheadBy\": \"1\" }"));
			Assert.AreEqual(99, Parse("{ \"getAheadBy\": 99 }").GetAheadBy);
		}

		[TestMethod]
		public void Lists()
		{
			Assert.AreEqual("\"tieOrder\" must be a list, such as [ \"Land\", \"Any\" ].", ErrorIn("{ \"tieOrder\": \"Land\" }"));
			Assert.AreEqual("\"tieOrder\", item 2: \"Water\" isn't a category. Use Land, Sea or Air.", ErrorIn("{ \"tieOrder\": [ \"Land\", \"Water\" ] }"));
			Assert.AreEqual("\"fallback\", item 1: 3 isn't a kind of unit. Use Land, Sea, Air or Any.", ErrorIn("{ \"fallback\": [ 3 ] }"));
			Assert.AreEqual("\"fallback\", item 1: \"None\" isn't a kind of unit. Use Land, Sea, Air or Any.", ErrorIn("{ \"fallback\": [ \"None\" ] }"));
		}

		[TestMethod]
		public void TieOrder_EveryCategoryOnce()
		{
			const string Expected = "\"tieOrder\" must list Land, Sea and Air once each, in any order.";
			Assert.AreEqual(Expected, ErrorIn("{ \"tieOrder\": [ \"Land\", \"Air\" ] }"));
			Assert.AreEqual(Expected, ErrorIn("{ \"tieOrder\": [ \"Land\", \"Air\", \"Air\" ] }"));
			Assert.AreEqual(Expected, ErrorIn("{ \"tieOrder\": [ \"Land\", \"Air\", \"Sea\", \"Sea\" ] }"));
		}

		[TestMethod]
		public void Fallback_NoKindTwice()
		{
			Assert.AreEqual("\"fallback\" lists a kind of unit twice.", ErrorIn("{ \"fallback\": [ \"Land\", \"land\" ] }"));
		}

		[TestMethod]
		public void Parse_NeedsText()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => Parse(null));
		}
	}
}
