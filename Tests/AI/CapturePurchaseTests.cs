using static TBS.Tests.AI.PurchaseDataTests;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	/// <summary>Part 0 of <see cref="PurchaseDecision"/>: buying units that can capture first (#50).</summary>
	[TestClass]
	public class CapturePurchaseTests
	{
		private static readonly UnitOption Mech = new UnitOption("Mech", UnitCategory.Land, 2500, "Factory") { CanCapture = true, Attack = 40 };
		private static readonly UnitOption Bike = new UnitOption("Bike", UnitCategory.Land, 2500, "Factory") { CanCapture = true, Attack = 30 };
		private static readonly UnitOption Recon = new UnitOption("Recon", UnitCategory.Land, 4000, "Factory") { CanCapture = true };
		private static readonly UnitOption[] Options = { Infantry, Mech, Bike, Recon, Tank, WarTank, Gunboat, Carrier, Copter, Fighter };

		/// <summary>The AI has a land unit and is outnumbered on land, so the other rules would buy a land unit.</summary>
		private static PurchaseRequest Request(int money, int captureUnits, int capturableBuildings, bool boughtRecently = false,
			string building = "Factory") =>
			PurchaseDataTests.Request(money, building, own: new UnitCounts(1, 0, 0), enemies: new UnitCounts(3, 1, 0),
				captureUnits: captureUnits, capturableBuildings: capturableBuildings,
				boughtCaptureUnitRecently: boughtRecently, options: Options);

		private static PurchaseResponse Decide(PurchaseRequest request) => new PurchaseDecision().Decide(request);

		[TestMethod]
		public void NoCaptureUnits_BuysTheMostExpensiveAffordableOne()
		{
			var response = Decide(Request(9000, captureUnits: 0, capturableBuildings: 0));

			Assert.AreEqual(Recon, response.Unit);
			Assert.AreEqual(PurchasePriority.Capture, response.Priority);
			Assert.AreEqual("no units that can capture", response.Reason);
		}

		[TestMethod]
		public void FewerCaptureUnitsThanBuildings_BuysOne()
		{
			var response = Decide(Request(9000, captureUnits: 2, capturableBuildings: 3));

			Assert.AreEqual(Recon, response.Unit);
			Assert.AreEqual("fewer units that can capture (2) than buildings to capture (3)", response.Reason);
		}

		[TestMethod]
		public void AsManyCaptureUnitsAsBuildings_LeavesItToTheOtherRules()
		{
			Assert.AreEqual(Tank, Decide(Request(9000, captureUnits: 3, capturableBuildings: 3)).Unit);
			Assert.AreEqual(Tank, Decide(Request(9000, captureUnits: 4, capturableBuildings: 3)).Unit);
		}

		[TestMethod]
		public void BoughtOneThisTurnOrLastTurn_LeavesItToTheOtherRules()
		{
			var response = Decide(Request(9000, captureUnits: 0, capturableBuildings: 3, boughtRecently: true));

			Assert.AreEqual(Tank, response.Unit);
			Assert.AreEqual(PurchasePriority.Land, response.Priority);
		}

		[TestMethod]
		public void ComesBeforeTheOtherRules()
		{
			// Enough for the most expensive unit: the Any rule would buy the War Tank.
			Assert.AreEqual(Recon, Decide(Request(16000, captureUnits: 0, capturableBuildings: 1)).Unit);
		}

		[TestMethod]
		public void SamePrice_TheHarderHitterFirst()
		{
			Assert.AreEqual(Mech, Decide(Request(3000, captureUnits: 0, capturableBuildings: 1)).Unit);
			Assert.AreEqual(Infantry, Decide(Request(2000, captureUnits: 0, capturableBuildings: 1)).Unit);
		}

		[TestMethod]
		public void NoneAffordable_LeavesItToTheOtherRules()
		{
			Assert.IsFalse(Decide(Request(1000, captureUnits: 0, capturableBuildings: 1)).HasAction, "nothing at all for 1000");

			var port = Decide(Request(9000, captureUnits: 0, capturableBuildings: 1, building: "Port"));
			Assert.AreEqual(Gunboat, port.Unit, "a port makes no units that can capture");
			Assert.AreNotEqual(PurchasePriority.Capture, port.Priority);
		}

		[TestMethod]
		public void WhyBuyACaptureUnit_NullWhenNotNeeded()
		{
			Assert.IsNull(PurchaseDecision.WhyBuyACaptureUnit(Request(9000, captureUnits: 1, capturableBuildings: 1)));
			Assert.IsNull(PurchaseDecision.WhyBuyACaptureUnit(Request(9000, captureUnits: 0, capturableBuildings: 5, boughtRecently: true)));
			Assert.IsNotNull(PurchaseDecision.WhyBuyACaptureUnit(Request(9000, captureUnits: 0, capturableBuildings: 0)));
		}
	}
}
