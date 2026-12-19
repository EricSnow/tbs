using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.UI.Layout;

namespace TBS.Tests.UI
{
	[TestClass]
	public class MenuFitTests
	{
		[TestMethod]
		public void AMenuThatFits_KeepsItsSize()
		{
			Assert.AreEqual(1f, MenuFit.Scale(3, 35, 175, 480));
			Assert.AreEqual(1f, MenuFit.Scale(12, 35, 175, 1080));
		}

		[TestMethod]
		public void ALongMenu_ShrinksUntilTheLastEntryFits()
		{
			var scale = MenuFit.Scale(12, 35, 175, 480);

			Assert.IsTrue(scale < 1);
			Assert.AreEqual(480 - MenuFit.BottomMargin, 175 + 11.5f * 35 * scale, 0.01f, "the bottom of the last entry");
		}

		[TestMethod]
		public void AWindowWithNoRoom_StillHasEntries()
		{
			Assert.AreEqual(0.1f, MenuFit.Scale(12, 35, 175, 100));
		}
	}
}
