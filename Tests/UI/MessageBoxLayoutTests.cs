using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Layout;

namespace TBS.Tests.UI
{
	[TestClass]
	public class MessageBoxLayoutTests
	{
		[TestMethod]
		public void TwoButtons_UnderTheText_Centred()
		{
			// Text 300×60; labels 30×20 and 70×20 → buttons 62×28 and 102×28, row 180 wide.
			var layout = MessageBoxLayout.Compute(new Point(800, 600), new Vector2(300, 60), new[] { new Vector2(30, 20), new Vector2(70, 20) });

			// Content 300 × (60 + 16 + 28 = 104).
			Assert.AreEqual(new Rectangle(218, 232, 364, 136), layout.Box);
			Assert.AreEqual(new Vector2(250, 248), layout.Text);
			Assert.AreEqual(2, layout.Buttons.Count);
			Assert.AreEqual(new Rectangle(310, 324, 62, 28), layout.Buttons[0]);
			Assert.AreEqual(new Rectangle(388, 324, 102, 28), layout.Buttons[1]);
		}

		[TestMethod]
		public void OneButton_IsCentredUnderTheText()
		{
			var layout = MessageBoxLayout.Compute(new Point(800, 600), new Vector2(300, 60), new[] { new Vector2(30, 20) });

			Assert.AreEqual(new Rectangle(369, 324, 62, 28), layout.Buttons[0]);
			Assert.AreEqual(400, layout.Buttons[0].Center.X, "centre of the screen");
		}

		[TestMethod]
		public void ButtonsWiderThanTheText_WidenTheBox_AndTheTextStaysCentred()
		{
			var layout = MessageBoxLayout.Compute(new Point(800, 600), new Vector2(100, 20), new[] { new Vector2(80, 20), new Vector2(80, 20) });

			// Buttons 112 wide each: row 112 + 16 + 112 = 240.
			Assert.AreEqual(240 + 64, layout.Box.Width);
			Assert.AreEqual(layout.Box.Center.X, (int)(layout.Text.X + 50));
			Assert.AreEqual(layout.Box.X + 32, layout.Buttons[0].X);
			Assert.AreEqual(layout.Box.Right - 32, layout.Buttons[1].Right);
		}

		[TestMethod]
		public void ButtonsOfDifferentHeights_AreCentredOnTheRow()
		{
			var layout = MessageBoxLayout.Compute(new Point(800, 600), new Vector2(300, 60), new[] { new Vector2(30, 20), new Vector2(30, 30) });

			Assert.AreEqual(layout.Buttons[0].Center.Y, layout.Buttons[1].Center.Y);
			Assert.AreEqual(layout.Box.Bottom - 16, layout.Buttons[1].Bottom);
		}

		[TestMethod]
		public void NoButtons_IsJustTheTextAndPadding()
		{
			var layout = MessageBoxLayout.Compute(new Point(800, 600), new Vector2(300, 60), new Vector2[0]);

			Assert.AreEqual(new Rectangle(218, 254, 364, 92), layout.Box);
			Assert.AreEqual(new Vector2(250, 270), layout.Text);
			Assert.AreEqual(0, layout.Buttons.Count);
		}
	}
}
