using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;

namespace TBS.Tests.Core
{
	[TestClass]
	public class TileDistanceTests
	{
		[TestMethod]
		[DataRow(2, 3, 0, 0, DisplayName = "the same tile")]
		[DataRow(5, 3, 3, 3, DisplayName = "along a row")]
		[DataRow(2, 1, 2, 2, DisplayName = "along a column")]
		[DataRow(3, 4, 2, 1, DisplayName = "one diagonal")]
		[DataRow(0, 4, 3, 2, DisplayName = "further across than down")]
		[DataRow(1, 0, 4, 3, DisplayName = "further up than across")]
		public void StepsCountADiagonalAsTwoAndAroundAsOne(int x, int y, int steps, int around)
		{
			var from = new Point(2, 3);
			var to = new Point(x, y);

			Assert.AreEqual(steps, TileDistance.Steps(from, to));
			Assert.AreEqual(steps, TileDistance.Steps(to, from), "the other way");
			Assert.AreEqual(around, TileDistance.Around(from, to));
			Assert.AreEqual(around, TileDistance.Around(to, from), "the other way");
		}
	}
}
