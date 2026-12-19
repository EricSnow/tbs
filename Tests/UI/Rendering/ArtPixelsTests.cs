using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class ArtPixelsTests
	{
		private static byte[] Prepared(params byte[] pixels)
		{
			ArtPixels.Prepare(pixels);
			return pixels;
		}

		[TestMethod]
		public void Magenta_BecomesSeeThrough()
		{
			CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 0 }, Prepared(255, 0, 255, 255));
		}

		[TestMethod]
		public void OpaqueColours_AreKept()
		{
			CollectionAssert.AreEqual(new byte[] { 255, 1, 255, 255, 10, 20, 30, 255 }, Prepared(255, 1, 255, 255, 10, 20, 30, 255));
		}

		[TestMethod]
		public void PartlySeeThroughColours_AreMultipliedByTheirAlpha()
		{
			CollectionAssert.AreEqual(new byte[] { 127, 50, 0, 127 }, Prepared(255, 101, 1, 127));
			CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 0 }, Prepared(10, 20, 30, 0), "invisible");
		}
	}
}
