using System;
using System.IO;
using System.Linq;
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

		/// <summary>
		/// The pictures look the same as through the content pipeline, which still builds
		/// them: they are neither compressed nor mipmapped, so an .xnb file ends with the pixels.
		/// </summary>
		[TestMethod]
		public void EveryPicture_IsTheSameAsThroughTheContentPipeline()
		{
			foreach (var picture in TestData.Art().Pictures)
			{
				var loaded = TestData.ArtBytes(picture);
				var built = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Content", picture.Path + ".xnb")).TakeLast(loaded.Length).ToArray();
				var difference = loaded.Zip(built, (a, b) => Math.Abs(a - b)).Max();
				// JPEG decoders may round differently.
				Assert.IsTrue(difference <= (picture.Extension == "jpg" ? 3 : 0), $"{picture.FileName} differs by up to {difference}");
			}
		}
	}
}
