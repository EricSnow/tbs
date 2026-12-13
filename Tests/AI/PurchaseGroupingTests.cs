using static TBS.Tests.AI.PurchaseDataTests;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	/// <summary>One grouping's buying rules (#97).</summary>
	[TestClass]
	public class PurchaseGroupingTests
	{
		private static readonly PurchaseGrouping Land = PurchaseGrouping.Land;
		private static readonly PurchaseSettings BuiltIn = PurchaseSettings.BuiltIn;

		private static PurchaseRequest LandRequest(int own, int enemy, int bought = 0, int money = 0, string[] free = null, UnitOption[] options = null) =>
			Request(money, free: free, own: new UnitCounts(own, 0, 0), enemies: new UnitCounts(enemy, 0, 0),
				bought: new UnitCounts(bought, 0, 0), options: options);

		[TestMethod]
		public void All_InTieBreakOrder()
		{
			CollectionAssert.AreEqual(new[] { PurchaseGrouping.Land, PurchaseGrouping.Air, PurchaseGrouping.Sea }, PurchaseGrouping.All.ToArray());
			Assert.AreEqual(UnitCategory.Sea, PurchaseGrouping.Sea.Category);
			Assert.AreEqual(PurchasePriority.Air, PurchaseGrouping.Air.Priority);
			Assert.AreEqual("in the air", PurchaseGrouping.Air.Where);
			Assert.AreEqual("Sea", PurchaseGrouping.Sea.ToString());
		}

		[TestMethod]
		public void Wanted_NotOutnumbered_None()
		{
			Assert.AreEqual(0, Land.Wanted(LandRequest(3, 3), BuiltIn));
			Assert.AreEqual(0, Land.Wanted(LandRequest(4, 3), BuiltIn));
		}

		[TestMethod]
		public void Wanted_OutnumberedByOne_DrawsLevel()
		{
			Assert.AreEqual(1, Land.Wanted(LandRequest(2, 3), BuiltIn));
		}

		[TestMethod]
		public void Wanted_OutnumberedByTwoOrMore_OutnumbersByOne()
		{
			Assert.AreEqual(3, Land.Wanted(LandRequest(1, 3), BuiltIn));
			Assert.AreEqual(6, Land.Wanted(LandRequest(0, 5), BuiltIn));
		}

		[TestMethod]
		public void Wanted_KeepsTheTargetFromTheStartOfTheTurn()
		{
			// 2 against 6 at the start of the turn; 3 bought since.
			Assert.AreEqual(2, Land.Wanted(LandRequest(5, 6, bought: 3), BuiltIn), "still aims for 7, not just 6");
			Assert.AreEqual(0, Land.Wanted(LandRequest(7, 6, bought: 5), BuiltIn));
			// Outnumbered by one at the start, so the target stays 6.
			Assert.AreEqual(0, Land.Wanted(LandRequest(6, 6, bought: 1), BuiltIn));
		}

		[TestMethod]
		public void WhyBuy_SaysByHowMuch()
		{
			Assert.AreEqual("outnumbered on land (2 against 3)", Land.WhyBuy(LandRequest(2, 3), BuiltIn));
			Assert.AreEqual("outnumbered on land (1 against 3); aiming for 4", Land.WhyBuy(LandRequest(1, 3), BuiltIn));
			Assert.AreEqual("outnumbered at sea (0 against 1)", PurchaseGrouping.Sea.WhyBuy(Request(0, enemies: new UnitCounts(0, 1, 0)), BuiltIn));
		}

		[TestMethod]
		public void CanBeMade_NeedsAFreeBuildingThatMakesIt()
		{
			Assert.IsTrue(Land.CanBeMade(LandRequest(0, 1)));
			Assert.IsFalse(PurchaseGrouping.Sea.CanBeMade(LandRequest(0, 1)), "a factory makes no ships");
			Assert.IsTrue(PurchaseGrouping.Sea.CanBeMade(LandRequest(0, 1, free: new[] { "Factory", "Port" })));
		}

		[TestMethod]
		public void Choose_ShareTheMoneyBetweenTheFreeBuildings()
		{
			var options = new[] { Infantry, Artillery, Tank, MediumTank, Gunboat };
			var twoFactories = new[] { "Factory", "Factory", "Port" };

			Assert.AreEqual(Artillery, Land.Choose(LandRequest(0, 5, money: 12000, free: twoFactories, options: options), 6, BuiltIn), "6000 each for 2 factories");
			Assert.AreEqual(MediumTank, Land.Choose(LandRequest(0, 5, money: 12000, free: twoFactories, options: options), 1, BuiltIn), "one wanted: all of it");
			Assert.AreEqual(Tank, Land.Choose(LandRequest(0, 5, money: 21000, free: new[] { "Factory", "Factory", "Factory" }, options: options), 3, BuiltIn), "7000 each");
		}

		[TestMethod]
		public void Choose_NothingFitsAShare_TheCheapestAffordable()
		{
			var options = new[] { Tank, MediumTank };

			Assert.AreEqual(Tank, Land.Choose(LandRequest(0, 5, money: 9000, free: new[] { "Factory", "Factory" }, options: options), 2, BuiltIn),
				"4500 each buys nothing, so the cheapest unit");
			Assert.IsNull(Land.Choose(LandRequest(0, 5, money: 5000, options: options), 2, BuiltIn), "nothing affordable");
		}

		[TestMethod]
		public void Choose_OnlyItsOwnGrouping()
		{
			Assert.AreEqual(Carrier, PurchaseGrouping.Sea.Choose(Request(30000, free: new[] { "Factory", "Port" }), 2, BuiltIn), "one port: all of it");
			Assert.IsNull(PurchaseGrouping.Sea.Choose(Request(5000, free: new[] { "Factory", "Port" }), 1, BuiltIn), "no ship for 5000, and never a land unit");
		}
	}
}
