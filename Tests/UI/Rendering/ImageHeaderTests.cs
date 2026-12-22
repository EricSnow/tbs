using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class ImageHeaderTests
	{
		private static readonly byte[] Png =
		{
			0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, // signature
			0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, // the IHDR chunk
			0, 0, 1, 44, 0, 0, 0, 5 // 300 × 5
		};

		/// <summary>A start of frame segment: 1050 rows of 1680 pixels.</summary>
		private static byte[] Frame(byte type) => new byte[] { 0xFF, type, 0, 8, 8, 0x04, 0x1A, 0x06, 0x90, 3 };

		private static readonly byte[] Application = { 0xFF, 0xE0, 0, 4, 1, 2 };

		private static byte[] Jpeg(params byte[][] segments) =>
			new byte[] { 0xFF, 0xD8 }.Concat(segments.SelectMany(s => s)).ToArray();

		[TestMethod]
		public void Png_HasItsSizeInTheFirstChunk()
		{
			Assert.AreEqual(new Point(300, 5), ImageHeader.ReadSize(Png));
		}

		[TestMethod]
		[DataRow((byte)0xC0, DisplayName = "baseline")]
		[DataRow((byte)0xC2, DisplayName = "progressive")]
		public void Jpeg_HasItsSizeInTheStartOfFrame(byte type)
		{
			Assert.AreEqual(new Point(1680, 1050), ImageHeader.ReadSize(Jpeg(Application, Frame(type))));
		}

		[TestMethod]
		[DataRow((byte)0xC4)]
		[DataRow((byte)0xC8)]
		[DataRow((byte)0xCC)]
		public void Jpeg_OtherSegmentsWithSimilarMarkers_AreSkipped(byte type)
		{
			var other = new byte[] { 0xFF, type, 0, 8, 1, 2, 3, 4, 5, 6 };

			Assert.AreEqual(new Point(1680, 1050), ImageHeader.ReadSize(Jpeg(other, Frame(0xC0))));
			Assert.IsNull(ImageHeader.ReadSize(Jpeg(other)));
		}

		[TestMethod]
		public void Jpeg_FillBytesBeforeAMarker_AreSkipped()
		{
			Assert.AreEqual(new Point(1680, 1050), ImageHeader.ReadSize(Jpeg(Application, new byte[] { 0xFF, 0xFF }, Frame(0xC0))));
		}

		[TestMethod]
		public void AFileCutShort_HasNoSize()
		{
			var jpeg = Jpeg(Application, Frame(0xC0));
			for (var length = 0; length < Png.Length; ++length)
				Assert.IsNull(ImageHeader.ReadSize(Png.AsSpan(0, length)), $"PNG, {length} bytes");
			for (var length = 0; length < jpeg.Length; ++length)
				Assert.IsNull(ImageHeader.ReadSize(jpeg.AsSpan(0, length)), $"JPEG, {length} bytes");
		}

		public static IEnumerable<object[]> DamagedFiles => new[]
		{
			new object[] { "another kind of file", new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 1, 0, 1, 0 } },
			new object[] { "a PNG without pixels", Png.Take(16).Concat(new byte[8]).ToArray() },
			new object[] { "a PNG with a negative size", Png.Take(16).Concat(Enumerable.Repeat((byte)0xFF, 8)).ToArray() },
			new object[] { "a JPEG segment shorter than its length", Jpeg(new byte[] { 0xFF, 0xE0, 0, 1 }, Frame(0xC0)) },
			new object[] { "a JPEG frame too short for a size", Jpeg(new byte[] { 0xFF, 0xC0, 0, 4, 8, 1, 2, 3, 4, 5, 6 }) },
			new object[] { "a JPEG without a marker where one should be", Jpeg(Application, new byte[] { 1, 2, 3, 4 }, Frame(0xC0)) }
		};

		[TestMethod]
		[DynamicData(nameof(DamagedFiles))]
		public void ADamagedFile_HasNoSize(string what, byte[] file)
		{
			Assert.IsNull(ImageHeader.ReadSize(file), what);
		}
	}
}
