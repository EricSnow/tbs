using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Reading Ranks.json, the bonuses of veteran units, and its mistakes (#210).</summary>
	[TestClass]
	public class RanksReaderTests
	{
		private static string ErrorIn(string json) => Assert.ThrowsExactly<InvalidDataException>(() => RanksReader.Read(json)).Message;

		[TestMethod]
		public void TheGamesFile_HasThreeRanks()
		{
			var ranks = RanksReader.Read(File.ReadAllText(TestData.RanksFile));

			Assert.AreEqual(3, ranks.Highest);
			Assert.AreEqual(new RankBonus(5, 5), ranks.Bonus(1));
			Assert.AreEqual(new RankBonus(10, 10), ranks.Bonus(2));
			Assert.AreEqual(new RankBonus(20, 15), ranks.Bonus(3));
		}

		[TestMethod]
		public void Read_AllowsCommentsAndTrailingCommas()
		{
			var ranks = RanksReader.Read("{ // veterans\n \"ranks\": [ { \"attack\": 7, \"defense\": 3, }, ], }");

			Assert.AreEqual(1, ranks.Highest);
			Assert.AreEqual(new RankBonus(7, 3), ranks.Bonus(1));
		}

		[TestMethod]
		public void Read_AnEmptyList_TurnsRanksOff()
		{
			var ranks = RanksReader.Read("{ \"ranks\": [] }");

			Assert.AreEqual(0, ranks.Highest);
			Assert.AreEqual(default, ranks.Bonus(0));
		}

		[TestMethod]
		public void Read_TheLimits_AreAllowed()
		{
			var ranks = RanksReader.Read("{ \"ranks\": [ { \"attack\": 0, \"defense\": 100 }, { \"attack\": 1000, \"defense\": 0 } ] }");

			Assert.AreEqual(new RankBonus(0, 100), ranks.Bonus(1));
			Assert.AreEqual(new RankBonus(1000, 0), ranks.Bonus(2));
		}

		[TestMethod]
		public void Bonus_RankZero_IsNone()
		{
			Assert.AreEqual(new RankBonus(0, 0), TestData.Catalog().Ranks.Bonus(0));
		}

		[TestMethod]
		public void Bonus_NoSuchRank_Throws()
		{
			var ranks = TestData.Catalog().Ranks;

			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ranks.Bonus(-1));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => ranks.Bonus(4));
		}

		[TestMethod]
		public void Read_InvalidJson_SaysWhichLine()
		{
			StringAssert.StartsWith(ErrorIn("{\n \"ranks\": [ {"), "Ranks.json: line ");
		}

		[TestMethod]
		[DataRow("{}", DisplayName = "No list")]
		[DataRow("{ \"ranks\": {} }", DisplayName = "Not a list")]
		[DataRow("[]", DisplayName = "Not an object")]
		public void Read_NoListOfRanks_Throws(string json)
		{
			StringAssert.StartsWith(ErrorIn(json), "Ranks.json");
		}

		[TestMethod]
		public void Read_AnUnknownName_Throws()
		{
			StringAssert.Contains(ErrorIn("{ \"ranks\": [], \"levels\": [] }"), "\"levels\"");
			StringAssert.Contains(ErrorIn("{ \"ranks\": [ { \"attack\": 1, \"defense\": 1, \"speed\": 1 } ] }"), "rank 1 has an unknown property \"speed\"");
		}

		[TestMethod]
		public void Read_ARankThatIsntAnObject_Throws()
		{
			StringAssert.StartsWith(ErrorIn("{ \"ranks\": [ { \"attack\": 1, \"defense\": 1 }, 5 ] }"), "Ranks.json: rank 2 must be an object");
		}

		[TestMethod]
		public void Read_AMissingValue_Throws()
		{
			Assert.AreEqual("Ranks.json: rank 1 has no \"defense\".", ErrorIn("{ \"ranks\": [ { \"attack\": 1 } ] }"));
			Assert.AreEqual("Ranks.json: rank 1 has no \"attack\".", ErrorIn("{ \"ranks\": [ { \"defense\": 1 } ] }"));
		}

		[TestMethod]
		[DataRow("\"attack\": -1", "\"attack\" must be a whole number from 0 to 1000, not -1.")]
		[DataRow("\"attack\": 1001", "\"attack\" must be a whole number from 0 to 1000, not 1001.")]
		[DataRow("\"attack\": 2.5", "\"attack\" must be a whole number from 0 to 1000, not 2.5.")]
		[DataRow("\"attack\": \"5\"", "\"attack\" must be a whole number from 0 to 1000, not \"5\".")]
		[DataRow("\"attack\": 99999999999", "\"attack\" must be a whole number from 0 to 1000, not 99999999999.")]
		public void Read_ABadAttack_Throws(string attack, string message)
		{
			Assert.AreEqual("Ranks.json: rank 1: " + message, ErrorIn($"{{ \"ranks\": [ {{ {attack}, \"defense\": 1 }} ] }}"));
		}

		[TestMethod]
		[DataRow("-1")]
		[DataRow("101")]
		[DataRow("null")]
		public void Read_ABadDefense_Throws(string defense)
		{
			Assert.AreEqual($"Ranks.json: rank 1: \"defense\" must be a whole number from 0 to 100, not {defense}.",
				ErrorIn($"{{ \"ranks\": [ {{ \"attack\": 1, \"defense\": {defense} }} ] }}"));
		}
	}
}
