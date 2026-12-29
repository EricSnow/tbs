using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Layout;

namespace TBS.Tests.UI
{
	[TestClass]
	public class HudLayoutTests
	{
		[TestMethod]
		public void MoneyFitsOnOneRow_RightAligned()
		{
			var bar = HudLayout.LayoutTopBar(800, 100, new[] { 150f, 150f }, 30);

			Assert.AreEqual(new Vector2(8, 8), bar.Day);
			Assert.AreEqual(new Vector2(468, 8), bar.Money[0]);
			Assert.AreEqual(new Vector2(642, 8), bar.Money[1]);
			Assert.AreEqual(46, bar.Height);
		}

		[TestMethod]
		public void NarrowWindows_WrapTheMoneyOntoMoreRows()
		{
			var bar = HudLayout.LayoutTopBar(400, 100, new[] { 150f, 150f, 150f }, 30);

			Assert.AreEqual(new Vector2(242, 8), bar.Money[0]);
			Assert.AreEqual(new Vector2(68, 38), bar.Money[1]);
			Assert.AreEqual(new Vector2(242, 38), bar.Money[2]);
			Assert.AreEqual(76, bar.Height);
		}

		[TestMethod]
		public void NoPlayers_StillLeavesRoomForTheDay()
		{
			var bar = HudLayout.LayoutTopBar(800, 100, new float[0], 30);

			Assert.AreEqual(0, bar.Money.Length);
			Assert.AreEqual(46, bar.Height);
		}

		[TestMethod]
		public void MapArea_IsBetweenTheBars()
		{
			Assert.AreEqual(new Rectangle(4, 50, 792, 368),
				HudLayout.MapArea(new Rectangle(0, 0, 800, 480), 46, HudLayout.BottomBarHeight));
			Assert.AreEqual(new Rectangle(4, 4, 792, 472),
				HudLayout.MapArea(new Rectangle(0, 0, 800, 480), 0, 0));
		}

		[TestMethod]
		public void BottomButton_IsAtTheRightOfTheBar_AboveTheFrameRate()
		{
			var window = new Rectangle(0, 0, 800, 480);
			var button = HudLayout.BottomButton(window, 170, 20);

			Assert.AreEqual(new Rectangle(622, 426, 170, 20), button);
			Assert.IsFalse(HudLayout.MapArea(window, 46, HudLayout.BottomBarHeight).Intersects(button), "never on the map");
			Assert.IsTrue(button.Bottom <= 480 - 28, "the frame rate starts there");
		}

		[TestMethod]
		public void MapArea_IsNeverEmpty()
		{
			var area = HudLayout.MapArea(new Rectangle(0, 0, 4, 50), 46, HudLayout.BottomBarHeight);

			Assert.AreEqual(1, area.Width);
			Assert.AreEqual(1, area.Height);
		}
	}
}
