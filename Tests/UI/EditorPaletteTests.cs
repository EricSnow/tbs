using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Layout;

namespace TBS.Tests.UI
{
	[TestClass]
	public class EditorPaletteTests
	{
		private static readonly Rectangle Window = new Rectangle(0, 0, 800, 480);
		private static readonly float[] TabWidths = { 60f, 70f, 40f, 50f };

		private static EditorPalette Layout(int items, int mostItems = 0, Rectangle? window = null) =>
			EditorPalette.Layout(window ?? Window, TabWidths, 100f, 50f, 20, items, mostItems);

		[TestMethod]
		public void TheBar_IsAlongTheBottom_SizedForOneRowOfItems()
		{
			var palette = Layout(14);

			// 8 margin + 20 text + 4 gap + 44 item + 8 margin = 84
			Assert.AreEqual(new Rectangle(0, 396, 800, 84), palette.Bar);
			Assert.AreEqual(new Rectangle(4, 4, 792, 388), palette.MapArea(Window));
		}

		[TestMethod]
		public void Tabs_GoLeftToRight_OnTheFirstRow()
		{
			var palette = Layout(14);

			Assert.AreEqual(new Rectangle(8, 404, 68, 20), palette.Tabs[0]);
			Assert.AreEqual(new Rectangle(80, 404, 78, 20), palette.Tabs[1]);
			Assert.AreEqual(4, palette.Tabs.Length);
		}

		[TestMethod]
		public void Selectors_AreRightAligned_OnTheFirstRow()
		{
			var palette = Layout(14);

			Assert.AreEqual(new Rectangle(734, 404, 58, 20), palette.Life);
			Assert.AreEqual(new Rectangle(622, 404, 108, 20), palette.Owner);
		}

		[TestMethod]
		public void Items_FillRowsThenWrap()
		{
			// (800 - 16 + 4) / 44 = 17 columns, so two rows; the bar starts at 480 - 132 = 348.
			var palette = Layout(20);

			Assert.AreEqual(new Rectangle(8, 380, 40, 44), palette.Items[0]);
			Assert.AreEqual(new Rectangle(52, 380, 40, 44), palette.Items[1]);
			Assert.AreEqual(new Rectangle(8, 428, 40, 44), palette.Items[17]);
			Assert.AreEqual(20, palette.Items.Length);
			Assert.AreEqual(132, palette.Bar.Height, "two rows of items");
		}

		[TestMethod]
		public void TheBarKeepsItsHeight_ForTheToolWithTheMostItems()
		{
			Assert.AreEqual(Layout(20).Bar, Layout(5, 20).Bar);
			Assert.AreEqual(5, Layout(5, 20).Items.Length);
		}

		[TestMethod]
		public void AVeryNarrowWindow_StillHasOneColumn()
		{
			var palette = Layout(3, 0, new Rectangle(0, 0, 30, 400));

			Assert.AreEqual(palette.Items[0].X, palette.Items[2].X);
			Assert.IsTrue(palette.Items[2].Y > palette.Items[1].Y);
		}

		[TestMethod]
		public void HitTest_FindsWhatIsUnderTheMouse()
		{
			var palette = Layout(14);

			Assert.AreEqual((PaletteHit.Tab, 1), palette.HitTest(new Point(90, 410)));
			Assert.AreEqual((PaletteHit.Item, 1), palette.HitTest(new Point(60, 440)));
			Assert.AreEqual((PaletteHit.Owner, -1), palette.HitTest(new Point(650, 410)));
			Assert.AreEqual((PaletteHit.Life, -1), palette.HitTest(new Point(750, 410)));
			Assert.AreEqual((PaletteHit.None, -1), palette.HitTest(new Point(400, 410)), "in the bar, between buttons");
			Assert.AreEqual((PaletteHit.None, -1), palette.HitTest(new Point(400, 100)), "above the bar");
		}
	}
}
