using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Layout;

namespace TBS.Tests.UI
{
	[TestClass]
	public class ChecklistLayoutTests
	{
		[TestMethod]
		public void AShortList_IsOneCentredColumnAtFullSize()
		{
			var layout = new ChecklistLayout(new Rectangle(100, 50, 400, 300), 200, 30, 3);

			Assert.AreEqual(1f, layout.Scale);
			Assert.AreEqual(3, layout.Rows);
			CollectionAssert.AreEqual(
				new[] { new Vector2(200, 65), new Vector2(200, 95), new Vector2(200, 125) },
				layout.Positions.ToArray());
		}

		[TestMethod]
		public void ALongerList_GoesOnInMoreColumns()
		{
			var layout = new ChecklistLayout(new Rectangle(0, 0, 432, 90), 200, 30, 5);

			Assert.AreEqual(1f, layout.Scale);
			Assert.AreEqual(3, layout.Rows);
			CollectionAssert.AreEqual(
				new[] { new Vector2(0, 15), new Vector2(0, 45), new Vector2(0, 75), new Vector2(232, 15), new Vector2(232, 45) },
				layout.Positions.ToArray());
		}

		[TestMethod]
		[DataRow(800, 480)]
		[DataRow(1280, 720)]
		[DataRow(1920, 1080)]
		public void EveryUnit_FitsInTheArea(int width, int height)
		{
			var area = new Rectangle(16, 120, width - 32, height - 190);

			var layout = new ChecklistLayout(area, 380, 36, 27);

			Assert.IsTrue(layout.Scale > 0.5f && layout.Scale <= 1f, $"scale {layout.Scale}");
			Assert.AreEqual(27, layout.Positions.Distinct().Count());
			foreach (var position in layout.Positions)
			{
				Assert.IsTrue(position.X >= area.Left - 0.01f && position.X + 380 * layout.Scale <= area.Right + 0.01f, $"{position} is too wide");
				Assert.IsTrue(position.Y - 18 * layout.Scale >= area.Top - 0.01f && position.Y + 18 * layout.Scale <= area.Bottom + 0.01f, $"{position} is too tall");
			}
		}

		[TestMethod]
		[DataRow(0, 1, 3, DisplayName = "right")]
		[DataRow(4, -1, 1, DisplayName = "left")]
		[DataRow(2, 1, 2, DisplayName = "the next column is shorter")]
		[DataRow(3, 1, 3, DisplayName = "there is no next column")]
		[DataRow(1, -1, 1, DisplayName = "there is no previous column")]
		public void Beside_IsTheSameRowInTheNextColumn(int index, int step, int expected)
		{
			var layout = new ChecklistLayout(new Rectangle(0, 0, 432, 90), 200, 30, 5);

			Assert.AreEqual(expected, layout.Beside(index, step));
		}

		[TestMethod]
		public void AList_NeedsAnEntry()
		{
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ChecklistLayout(new Rectangle(0, 0, 100, 100), 50, 10, 0));
		}
	}
}
