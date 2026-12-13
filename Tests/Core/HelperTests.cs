using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core;
using TBS.UI;

namespace TBS.Tests.Core
{
	[TestClass]
	public class GamePathsTests
	{
		[TestMethod]
		[DataRow("My map", true)]
		[DataRow("1C1 - It's war!", true)]
		[DataRow("", false)]
		[DataRow("   ", false)]
		[DataRow(" leading", false)]
		[DataRow("trailing ", false)]
		[DataRow("dot.", false)]
		[DataRow("a/b", false)]
		[DataRow("a\\b", false)]
		[DataRow("a:b", false)]
		[DataRow("a?b", false)]
		[DataRow("# comment", false)]
		[DataRow("Island #2", true)]
		[DataRow(null, false)]
		public void IsValidMapName(string name, bool valid)
		{
			Assert.AreEqual(valid, GamePaths.IsValidMapName(name));
		}

		[TestMethod]
		public void Paths_AreInTheContentFolderNextToTheGame()
		{
			Assert.AreEqual(Path.Combine(System.AppContext.BaseDirectory, "Content"), GamePaths.ContentDirectory);
			Assert.AreEqual(Path.Combine(GamePaths.ContentDirectory, "Maps"), GamePaths.MapsDirectory);
			Assert.AreEqual(Path.Combine(GamePaths.ContentDirectory, "Settings"), GamePaths.LegacySettingsDirectory, "settings used to live here; now they are per user");
			Assert.AreEqual(Path.Combine(GamePaths.ContentDirectory, "Units.xml"), GamePaths.UnitsFile);
		}

		[TestMethod]
		public void UserMaps_AreInTheUsersSettingsFolder()
		{
			Assert.AreEqual(Path.Combine(GamePaths.SettingsDirectory, "Maps"), GamePaths.UserMapsDirectory);
		}
	}

	[TestClass]
	public class DisplayResolutionsTests
	{
		private static Point[] P(params int[] xy) =>
			Enumerable.Range(0, xy.Length / 2).Select(i => new Point(xy[i * 2], xy[i * 2 + 1])).ToArray();

		[TestMethod]
		public void WideDisplay_OffersMatchingSizesThatFitPlus800x600()
		{
			var sizes = DisplayResolutions.ForDisplay(1920, 1080, new Point(1280, 720));

			CollectionAssert.AreEqual(P(800, 600, 1280, 720, 1366, 768, 1920, 1080), sizes);
		}

		[TestMethod]
		public void SavedSizeNotInTheList_IsAddedInOrder()
		{
			var sizes = DisplayResolutions.ForDisplay(1920, 1080, new Point(800, 480));

			CollectionAssert.AreEqual(P(800, 480, 800, 600, 1280, 720, 1366, 768, 1920, 1080), sizes);
		}

		[TestMethod]
		public void FourByThreeDisplay()
		{
			CollectionAssert.AreEqual(P(640, 480, 800, 600, 1024, 768), DisplayResolutions.ForDisplay(1024, 768, new Point(800, 600)));
		}

		[TestMethod]
		public void Common_IsSortedByWidth()
		{
			var widths = DisplayResolutions.Common.Select(p => p.X).ToList();
			CollectionAssert.AreEqual(widths.OrderBy(w => w).ToList(), widths);
		}
	}
}
