using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Tests.Core;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class CargoCaptionTests
	{
		private static readonly Point Carrier = new Point(1, 1);

		[TestMethod]
		public void ListsTheUnitsAboard_InOrder_WithLifeWhenNotFull()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.PlaceUnit(Carrier, "Transport Copter", 1, 6);
			document.LoadUnit(Carrier, "Medium Tank", 10);
			document.LoadUnit(Carrier, "Infantry", 8);

			Assert.AreEqual("Transport Copter: Medium Tank, Infantry (8)", CargoCaption.For(document, Carrier));
		}

		[TestMethod]
		public void IsNull_ForAnEmptyCarrier_AnotherUnit_OrNoUnit()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.PlaceUnit(Carrier, "Lander", 1, 10);

			Assert.IsNull(CargoCaption.For(document, Carrier), "empty carrier");
			Assert.IsNull(CargoCaption.For(document, new Point(0, 1)), "an Infantry");
			Assert.IsNull(CargoCaption.For(document, new Point(2, 1)), "no unit");
		}
	}
}
