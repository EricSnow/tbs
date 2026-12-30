using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class MapFileFormatTests
	{
		[TestMethod]
		[DataRow(1, 10)]
		[DataRow(7, 70)]
		[DataRow(10, 100)]
		public void LifeFromFile_CountsInTenths(int tenths, int life) =>
			Assert.AreEqual(life, MapFileFormat.LifeFromFile(tenths));

		[TestMethod]
		[DataRow(100, 10)]
		[DataRow(70, 7)]
		[DataRow(61, 7)]
		[DataRow(1, 1)]
		[DataRow(0, 1)]
		public void LifeInFile_RoundsUpToTenthsAndKeepsAtLeastOne(int life, int tenths)
		{
			var unit = TestData.Catalog().Create("Infantry", new Player(1, 1), Point.Zero);
			unit.Life = life;

			Assert.AreEqual(tenths, MapFileFormat.LifeInFile(unit));
		}

		[TestMethod]
		public void EveryLifeAFileCanHold_ReadsBackTheSame()
		{
			var unit = TestData.Catalog().Create("Infantry", new Player(1, 1), Point.Zero);
			for (var tenths = MapDocument.MinLife; tenths <= MapDocument.MaxLife; ++tenths)
			{
				unit.Life = MapFileFormat.LifeFromFile(tenths);
				Assert.AreEqual(tenths, MapFileFormat.LifeInFile(unit));
			}
		}
	}
}
