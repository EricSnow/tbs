using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Layout;

namespace TBS.Tests.UI
{
	[TestClass]
	public class ContextMenuLayoutTests
	{
		private static readonly Rectangle Window = new Rectangle(0, 0, 800, 480);

		/// <summary>A menu of three entries, the widest 60 pixels, with edge sprites of 5 pixels each.</summary>
		private static ContextMenuLayout At(int x, int y) =>
			new ContextMenuLayout(new Point(x, y), new[] { 40, 60, 50 }, 10, Window);

		[TestMethod]
		public void Constructor_NeedsAnEntry()
		{
			Assert.ThrowsExactly<ArgumentException>(() => new ContextMenuLayout(Point.Zero, null, 10, Window));
			Assert.ThrowsExactly<ArgumentException>(() => new ContextMenuLayout(Point.Zero, new int[0], 10, Window));
		}

		[TestMethod]
		public void Rows_AreAsWideAsTheWidestLabel_OneBelowTheOther()
		{
			var layout = At(100, 200);

			Assert.AreEqual(new Point(100, 200), layout.Position);
			Assert.AreEqual(62, layout.MiddleWidth);
			CollectionAssert.AreEqual(
				new[]
				{
					new Rectangle(102, 202, 72, 16),
					new Rectangle(102, 218, 72, 16),
					new Rectangle(102, 234, 72, 16),
				},
				layout.Rows.ToArray());
		}

		[TestMethod]
		[DataRow(102, 202, 0, DisplayName = "the first pixel of the first entry")]
		[DataRow(173, 217, 0, DisplayName = "the last pixel of the first entry")]
		[DataRow(102, 218, 1, DisplayName = "the first line of the second entry")]
		[DataRow(102, 233, 1, DisplayName = "the last line of the second entry")]
		[DataRow(102, 234, 2, DisplayName = "the first line of the last entry")]
		[DataRow(173, 249, 2, DisplayName = "the last pixel of the last entry")]
		public void RowAt_FindsTheEntryUnderTheMouse(int x, int y, int row)
		{
			Assert.AreEqual(row, At(100, 200).RowAt(new Point(x, y)));
		}

		[TestMethod]
		[DataRow(101, 210, DisplayName = "left of the entries")]
		[DataRow(174, 210, DisplayName = "right of the entries")]
		[DataRow(110, 201, DisplayName = "above the entries")]
		[DataRow(110, 250, DisplayName = "below the entries")]
		[DataRow(-1, -1, DisplayName = "the window isn't active")]
		public void RowAt_OutsideTheEntries_IsMinusOne(int x, int y)
		{
			Assert.AreEqual(-1, At(100, 200).RowAt(new Point(x, y)));
		}

		[TestMethod]
		public void NearTheBottomRightCorner_TheMenuAndItsRowsMoveBackInside()
		{
			var layout = At(790, 470);

			// The menu is 74 by 50 pixels.
			Assert.AreEqual(new Point(726, 430), layout.Position);
			Assert.AreEqual(0, layout.RowAt(new Point(728, 432)));
			Assert.AreEqual(2, layout.RowAt(new Point(799, 479)));
		}

		[TestMethod]
		public void PastTheTopLeftCorner_TheMenuMovesBackInside()
		{
			Assert.AreEqual(Point.Zero, At(-5, -5).Position);
		}
	}
}
