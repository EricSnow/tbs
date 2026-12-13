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
		internal static readonly UnitOption Gunboat = new UnitOption("Gunboat", UnitCategory.Sea, 6000, "Port");
		internal static readonly UnitOption Carrier = new UnitOption("Carrier", UnitCategory.Sea, 28000, "Port");
		internal static readonly UnitOption Copter = new UnitOption("Transport Copter", UnitCategory.Air, 5000, "Airport");
		internal static readonly UnitOption Fighter = new UnitOption("Fighter", UnitCategory.Air, 20000, "Airport");
		internal static readonly UnitOption[] AllOptions = { Infantry, Tank, WarTank, Gunboat, Carrier, Copter, Fighter };

		/// <remarks>
		/// By default the AI bought a unit that can capture recently, so the rule that
		/// buys one first (#50) leaves the decision to the other rules.
		/// </remarks>
		internal static PurchaseRequest Request(int money, string building = "Factory", string[] free = null,
			UnitCounts own = null, UnitCounts enemies = null, bool enemyCanCapture = false,
			int captureUnits = 0, int capturableBuildings = 0, bool boughtCaptureUnitRecently = true, UnitOption[] options = null) =>
			new PurchaseRequest(money, building, free ?? new[] { building }, options ?? AllOptions,
				own ?? UnitCounts.None, enemies ?? UnitCounts.None, enemyCanCapture,
				captureUnits, capturableBuildings, boughtCaptureUnitRecently);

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
			Assert.AreEqual(0, UnitCounts.None.Total);
		}

		[TestMethod]
		public void Request_KeepsItsFields()
		{
			var request = new PurchaseRequest(9000, "Factory", new[] { "Factory", "Factory", "Port" }, AllOptions,
				new UnitCounts(1, 0, 0), new UnitCounts(0, 2, 0), true);

			Assert.AreEqual(9000, request.Money);
			Assert.AreEqual("Factory", request.Building);
			CollectionAssert.AreEqual(new[] { "Factory", "Port" }, request.FreeBuildings.ToArray(), "duplicates removed");
			Assert.AreEqual(AllOptions.Length, request.Options.Count);
			Assert.AreEqual(1, request.Own.Land);
			Assert.AreEqual(2, request.Enemies.Sea);
			Assert.IsTrue(request.EnemyCanCapture);
			Assert.AreEqual(0, request.CaptureUnits, "by default");
			Assert.AreEqual(0, request.CapturableBuildings);
			Assert.IsFalse(request.BoughtCaptureUnitRecently);

			var capture = new PurchaseRequest(9000, "Factory", new[] { "Factory" }, AllOptions,
				UnitCounts.None, UnitCounts.None, false, 2, 5, true);
			Assert.AreEqual(2, capture.CaptureUnits);
			Assert.AreEqual(5, capture.CapturableBuildings);
			Assert.IsTrue(capture.BoughtCaptureUnitRecently);
		}

		[TestMethod]
		public void Request_Affordable_IsWhatThisBuildingMakesWithinTheMoney()
		{
			CollectionAssert.AreEqual(new[] { Infantry, Tank }, Request(7000).Affordable.ToArray());
			CollectionAssert.AreEqual(new[] { Gunboat }, Request(7000, "Port").Affordable.ToArray());
			Assert.AreEqual(0, Request(1000).Affordable.Count());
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
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PurchaseRequest(-1, "Factory", new string[0], AllOptions, UnitCounts.None, UnitCounts.None, false));
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseRequest(0, null, new string[0], AllOptions, UnitCounts.None, UnitCounts.None, false));
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseRequest(0, "Factory", null, AllOptions, UnitCounts.None, UnitCounts.None, false));
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseRequest(0, "Factory", new string[0], null, UnitCounts.None, UnitCounts.None, false));
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseRequest(0, "Factory", new string[0], AllOptions, null, UnitCounts.None, false));
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseRequest(0, "Factory", new string[0], AllOptions, UnitCounts.None, null, false));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PurchaseRequest(0, "Factory", new string[0], AllOptions, UnitCounts.None, UnitCounts.None, false, -1, 0));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PurchaseRequest(0, "Factory", new string[0], AllOptions, UnitCounts.None, UnitCounts.None, false, 0, -1));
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
