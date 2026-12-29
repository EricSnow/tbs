using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Layout;

namespace TBS.Tests.UI
{
	[TestClass]
	public class EntryArrowsTests
	{
		private static readonly Point Arrow = new Point(22, 28);
		private const int Window = 800;

		/// <summary>An entry of some width, centred in the window as the menus do.</summary>
		private static Rectangle Entry(int width) => new Rectangle(Window / 2 - width / 2, 160, width, 34);

		private static Rectangle Bounds(int width, int widest, int step) => EntryArrows.Bounds(Entry(width), widest, Arrow, Window, step);

		[TestMethod]
		public void TheArrows_AreOnBothSides_ClearOfThePulsingText()
		{
			// Half of 200, a tenth wider, is 110; then the gap.
			Assert.AreEqual(new Rectangle(400 - 110 - 16 - 22, 163, 22, 28), Bounds(200, 200, -1));
			Assert.AreEqual(new Rectangle(400 + 110 + 16, 163, 22, 28), Bounds(200, 200, 1));
		}

		[TestMethod]
		[DataRow(-1)]
		[DataRow(1)]
		public void TheArrows_StayWhereTheyAre_WhateverTheTextShown(int step)
		{
			foreach (var width in new[] { 80, 81, 137, 300 })
				Assert.AreEqual(Bounds(300, 300, step), Bounds(width, 300, step), $"{width} wide");
		}

		[TestMethod]
		public void WithATextTooLongForTheWindow_TheArrowsStayInIt()
		{
			Assert.AreEqual(EntryArrows.Margin, Bounds(300, 2000, -1).Left);
			Assert.AreEqual(Window - EntryArrows.Margin, Bounds(300, 2000, 1).Right);
		}
	}
}
