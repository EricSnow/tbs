using static TBS.Tests.AI.PurchaseDataTests;
using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	/// <summary>What each of <see cref="PurchaseSettings"/> changes in the purchase decision (#31).</summary>
	[TestClass]
	public class PurchaseSettingsTests
	{
		private static readonly UnitCounts OneLand = new UnitCounts(1, 0, 0);

		private static PurchaseResponse Decide(PurchaseSettings settings, PurchaseRequest request) => new PurchaseDecision(settings).Decide(request);

		private static PurchaseSettings With(Func<PurchaseSettings, PurchaseSettings> change) => change(PurchaseSettings.BuiltIn);

		[TestMethod]
		public void TheDefaultDecision_UsesTheBuiltInSettings()
		{
			Assert.AreSame(PurchaseSettings.BuiltIn, new PurchaseDecision().Settings);
			Assert.ThrowsExactly<ArgumentNullException>(() => new PurchaseDecision(null));
		}

		[TestMethod]
		public void BuyCaptureUnits()
		{
			var request = Request(9000, own: OneLand, enemies: new UnitCounts(2, 0, 0), captureUnits: 0, capturableBuildings: 3, boughtCaptureUnitRecently: false);

			Assert.AreEqual(PurchasePriority.Capture, Decide(PurchaseSettings.BuiltIn, request).Priority);
			Assert.AreEqual(Tank, Decide(With(s => s with { BuyCaptureUnits = false }), request).Unit, "the best land unit instead");
		}

		[TestMethod]
		public void BuyMostExpensiveWhenAffordable()
		{
			var request = Request(16000, own: OneLand);

			Assert.AreEqual(WarTank, Decide(PurchaseSettings.BuiltIn, request).Unit);
			Assert.IsFalse(Decide(With(s => s with { BuyMostExpensiveWhenAffordable = false }), request).HasAction, "not outnumbered: saves");
		}

		[TestMethod]
		public void GetAheadWhenBehindBy()
		{
			var request = Request(9000, own: OneLand, enemies: new UnitCounts(2, 0, 0));
			var settings = With(s => s with { GetAheadWhenBehindBy = 1 });

			Assert.AreEqual(1, PurchaseGrouping.Land.Wanted(request, PurchaseSettings.BuiltIn), "behind by 1: draw level");
			Assert.AreEqual(2, PurchaseGrouping.Land.Wanted(request, settings), "behind by 1 is enough to get ahead");
			Assert.AreEqual("outnumbered on land (1 against 2); aiming for 3", Decide(settings, request).Reason);
		}

		[TestMethod]
		public void GetAheadBy()
		{
			var request = Request(0, enemies: new UnitCounts(4, 0, 0));

			Assert.AreEqual(5, PurchaseGrouping.Land.Wanted(request, PurchaseSettings.BuiltIn));
			Assert.AreEqual(4, PurchaseGrouping.Land.Wanted(request, With(s => s with { GetAheadBy = 0 })), "draw level");
			Assert.AreEqual(7, PurchaseGrouping.Land.Wanted(request, With(s => s with { GetAheadBy = 3 })));
		}

		[TestMethod]
		public void ShareMoney()
		{
			var request = Request(12000, free: new[] { "Factory", "Factory" }, own: new UnitCounts(2, 0, 0), enemies: new UnitCounts(6, 0, 0),
				options: new[] { Infantry, Artillery, Tank, MediumTank, WarTank });

			Assert.AreEqual(Artillery, Decide(PurchaseSettings.BuiltIn, request).Unit, "6000 each");
			Assert.AreEqual(MediumTank, Decide(With(s => s with { ShareMoney = false }), request).Unit, "the best unit");
		}

		[TestMethod]
		public void TieOrder()
		{
			var request = Request(5000, own: new UnitCounts(1, 1, 1), enemies: new UnitCounts(2, 2, 2));
			var settings = With(s => s with { TieOrder = new[] { UnitCategory.Sea, UnitCategory.Land, UnitCategory.Air } });

			CollectionAssert.AreEqual(new[] { PurchaseGrouping.Sea, PurchaseGrouping.Land, PurchaseGrouping.Air },
				PurchaseDecision.Plan(request, settings).Select(step => step.Grouping).ToArray());
		}

		[TestMethod]
		public void Fallback()
		{
			// Outnumbered in the air, but the only free building is a factory.
			var request = Request(9000, own: OneLand, enemies: new UnitCounts(1, 0, 1));

			Assert.AreEqual(Tank, Decide(PurchaseSettings.BuiltIn, request).Unit);
			Assert.IsFalse(Decide(With(s => s with { Fallback = new PurchasePriority[0] }), request).HasAction, "no fallback");

			var any = Decide(With(s => s with { Fallback = new[] { PurchasePriority.Sea, PurchasePriority.Any } }), request);
			Assert.AreEqual(Tank, any.Unit, "no ship here, so any unit");
			Assert.AreEqual("outnumbered in the air (0 against 1); no free building makes Air units, so Any", any.Reason);
		}

		[TestMethod]
		public void For_FindsEachCategorysGrouping()
		{
			Assert.AreSame(PurchaseGrouping.Air, PurchaseGrouping.For(UnitCategory.Air));
			Assert.AreSame(PurchaseGrouping.Sea, PurchaseGrouping.For(UnitCategory.Sea));
		}
	}
}
