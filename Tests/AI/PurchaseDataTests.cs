using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	[TestClass]
	public class PurchaseDataTests
	{
		internal static readonly UnitOption Infantry = new UnitOption("Infantry", UnitCategory.Land, 1500, "Factory") { CanCapture = true };
		internal static readonly UnitOption Tank = new UnitOption("Tank", UnitCategory.Land, 7000, "Factory");
		internal static readonly UnitOption WarTank = new UnitOption("War Tank", UnitCategory.Land, 16000, "Factory");
		internal static readonly UnitOption Artillery = new UnitOption("Artillery", UnitCategory.Land, 6000, "Factory");
		internal static readonly UnitOption MediumTank = new UnitOption("Medium Tank", UnitCategory.Land, 12000, "Factory");
		internal static readonly UnitOption Gunboat = new UnitOption("Gunboat", UnitCategory.Sea, 6000, "Port");
		internal static readonly UnitOption Carrier = new UnitOption("Carrier", UnitCategory.Sea, 28000, "Port");
		internal static readonly UnitOption Copter = new UnitOption("Transport Copter", UnitCategory.Air, 5000, "Airport");
		internal static readonly UnitOption Fighter = new UnitOption("Fighter", UnitCategory.Air, 20000, "Airport");
		internal static readonly UnitOption[] AllOptions = { Infantry, Tank, WarTank, Gunboat, Carrier, Copter, Fighter };

		/// <remarks>
		/// By default the AI bought a unit that can capture recently, so the rule that
		/// buys one first (#50) leaves the decision to the other rules.
		/// </remarks>
		/// <param name="building">The only free building, unless <paramref name="free"/> lists them.</param>
		/// <param name="enemies">The one enemy player's units.</param>
		internal static PurchaseRequest Request(int money, string building = "Factory", string[] free = null,
			UnitCounts own = null, UnitCounts enemies = null, bool enemyCanCapture = false,
			int captureUnits = 0, int capturableBuildings = 0, bool boughtCaptureUnitRecently = true, UnitOption[] options = null,
			UnitCounts bought = null) =>
			new PurchaseRequest(money, free ?? new[] { building }, options ?? AllOptions,
				own ?? UnitCounts.None, new[] { enemies ?? UnitCounts.None }, enemyCanCapture,
				captureUnits, capturableBuildings, boughtCaptureUnitRecently, bought);

		[TestMethod]
		public void UnitOption_MatchesPriorities()
		{
			Assert.IsTrue(Tank.Matches(PurchasePriority.Any));
			Assert.IsTrue(Tank.Matches(PurchasePriority.Land));
			Assert.IsFalse(Tank.Matches(PurchasePriority.Sea));
			Assert.IsFalse(Tank.Matches(PurchasePriority.None));
			Assert.IsTrue(Gunboat.Matches(PurchasePriority.Sea));
			Assert.IsFalse(Gunboat.Matches(PurchasePriority.Air));
			Assert.IsTrue(Fighter.Matches(PurchasePriority.Air));
			Assert.IsFalse(Fighter.Matches(PurchasePriority.Land));
			Assert.IsTrue(Infantry.Matches(PurchasePriority.Capture));
			Assert.IsFalse(Tank.Matches(PurchasePriority.Capture));
		}

		[TestMethod]
		public void UnitOption_StatsDefaultToZero()
		{
			Assert.AreEqual(0, Tank.Attack);
			Assert.AreEqual(0, Tank.Toughness);
			Assert.AreEqual(0, Tank.Movement);
			Assert.IsFalse(Tank.CanCapture);

			var withStats = Tank with { Attack = 42.5, Toughness = 1.8, Movement = 6 };
			Assert.AreEqual(42.5, withStats.Attack);
			Assert.AreEqual(1.8, withStats.Toughness);
			Assert.AreEqual(6, withStats.Movement);
			Assert.AreNotEqual(Tank, withStats);
		}

		[TestMethod]
		public void UnitCounts_CountByCategory()
		{
			var counts = UnitCounts.Of(new[] { UnitCategory.Land, UnitCategory.Air, UnitCategory.Land });

			Assert.AreEqual(new UnitCounts(2, 0, 1), counts);
			Assert.AreEqual(3, counts.Total);
			Assert.AreEqual(6, new UnitCounts(1, 2, 3).Total);
			Assert.AreEqual(0, UnitCounts.None.Total);
			Assert.AreEqual(2, counts[UnitCategory.Land]);
			Assert.AreEqual(0, counts[UnitCategory.Sea]);
			Assert.AreEqual(1, counts[UnitCategory.Air]);
		}

		[TestMethod]
		public void UnitCounts_MostOfEach_TakesEachCategoryOnItsOwn()
		{
			var most = UnitCounts.MostOfEach(new[] { new UnitCounts(5, 0, 1), new UnitCounts(2, 3, 0), null });

			Assert.AreEqual(new UnitCounts(5, 3, 1), most, "land from one player, sea and air from others");
			Assert.AreEqual(UnitCounts.None, UnitCounts.MostOfEach(new UnitCounts[0]), "no enemies");
		}

		[TestMethod]
		public void Request_KeepsItsFields()
		{
			var request = new PurchaseRequest(9000, new[] { "Factory", "Factory", "Port" }, AllOptions,
				new UnitCounts(1, 0, 0), new[] { new UnitCounts(1, 2, 0), new UnitCounts(3, 0, 0) }, true);

			Assert.AreEqual(9000, request.Money);
			CollectionAssert.AreEqual(new[] { "Factory", "Factory", "Port" }, request.FreeBuildings.ToArray(), "one entry per building");
			Assert.AreEqual(AllOptions.Length, request.Options.Count);
			Assert.AreEqual(1, request.Own.Land);
			Assert.AreEqual(new UnitCounts(3, 2, 0), request.Enemies, "the strongest enemy in each grouping");
			Assert.IsTrue(request.EnemyCanCapture);
			Assert.AreEqual(0, request.CaptureUnits, "by default");
			Assert.AreEqual(0, request.CapturableBuildings);
			Assert.IsFalse(request.BoughtCaptureUnitRecently);
			Assert.AreEqual(UnitCounts.None, request.BoughtThisTurn);

			var capture = new PurchaseRequest(9000, new[] { "Factory" }, AllOptions,
				UnitCounts.None, new UnitCounts[0], false, 2, 5, true, new UnitCounts(1, 0, 0));
			Assert.AreEqual(2, capture.CaptureUnits);
			Assert.AreEqual(5, capture.CapturableBuildings);
			Assert.IsTrue(capture.BoughtCaptureUnitRecently);
			Assert.AreEqual(new UnitCounts(1, 0, 0), capture.BoughtThisTurn);
		}

		[TestMethod]
		public void Request_Affordable_IsWhatTheFreeBuildingsMakeWithinTheMoney()
		{
			CollectionAssert.AreEqual(new[] { Infantry, Tank }, Request(7000).Affordable.ToArray());
			CollectionAssert.AreEqual(new[] { Gunboat }, Request(7000, "Port").Affordable.ToArray());
			CollectionAssert.AreEqual(new[] { Infantry, Tank, Gunboat }, Request(7000, free: new[] { "Factory", "Port" }).Affordable.ToArray());
			Assert.AreEqual(0, Request(1000).Affordable.Count());
		}

		[TestMethod]
		public void Request_FreeBuildingsFor_CountsTheBuildingsThatMakeACategory()
		{
			var request = Request(0, free: new[] { "Factory", "Factory", "Port", "Lab" });

			Assert.AreEqual(2, request.FreeBuildingsFor(UnitCategory.Land));
			Assert.AreEqual(1, request.FreeBuildingsFor(UnitCategory.Sea));
			Assert.AreEqual(0, request.FreeBuildingsFor(UnitCategory.Air));
		}

		[TestMethod]
		public void Request_MostExpensiveAvailable_LooksAtAllFreeBuildings()
		{
			Assert.AreEqual(16000, Request(0).MostExpensiveAvailable);
			Assert.AreEqual(28000, Request(0, free: new[] { "Factory", "Port" }).MostExpensiveAvailable);
			Assert.IsNull(Request(0, free: new[] { "Lab" }).MostExpensiveAvailable);
		}

		[TestMethod]
		public void Request_RejectsBadValues()
		{
			var none = new UnitCounts[0];
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PurchaseRequest(-1, new string[0], AllOptions, UnitCounts.None, none, false));
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseRequest(0, null, AllOptions, UnitCounts.None, none, false));
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseRequest(0, new string[0], null, UnitCounts.None, none, false));
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseRequest(0, new string[0], AllOptions, null, none, false));
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseRequest(0, new string[0], AllOptions, UnitCounts.None, null, false));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PurchaseRequest(0, new string[0], AllOptions, UnitCounts.None, none, false, -1, 0));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PurchaseRequest(0, new string[0], AllOptions, UnitCounts.None, none, false, 0, -1));
		}

		[TestMethod]
		public void Response_BuyOrNothing()
		{
			var buy = PurchaseResponse.Buy(Tank, PurchasePriority.Land, "outnumbered");
			Assert.IsTrue(buy.HasAction);
			Assert.AreSame(Tank, buy.Unit);
			Assert.AreEqual(PurchasePriority.Land, buy.Priority);
			Assert.AreEqual("outnumbered", buy.Reason);

			var nothing = PurchaseResponse.Nothing(PurchasePriority.None, "even");
			Assert.IsFalse(nothing.HasAction);
			Assert.IsNull(nothing.Unit);

			Assert.ThrowsExactly<ArgumentNullException>(() => PurchaseResponse.Buy(null, PurchasePriority.Any, ""));
		}
	}
}
