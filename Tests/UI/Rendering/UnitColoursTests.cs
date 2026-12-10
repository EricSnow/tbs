using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class UnitColoursTests
	{
		private static readonly Color Red = new Color(214, 72, 40);
		private static readonly Color DarkRed = new Color(90, 30, 20);

		[TestMethod]
		public void Colours1And2_ComeFromTheSheet()
		{
			Assert.AreEqual(Red, UnitColours.Recolour(Red, 1));
			Assert.AreEqual(Red, UnitColours.Recolour(Red, 2));
		}

		[TestMethod]
		public void Colour3_IsYellow()
		{
			var c = UnitColours.Recolour(Red, 3);

			Assert.IsTrue(c.R > 200 && c.G > 150 && c.B < 100, c.ToString());
		}

		[TestMethod]
		public void Colour4_IsGreen()
		{
			var c = UnitColours.Recolour(Red, 4);

			Assert.IsTrue(c.G > c.R && c.G > c.B, c.ToString());
		}

		[TestMethod]
		public void Colour5_IsDarkGrey()
		{
			var c = UnitColours.Recolour(Red, 5);

			Assert.IsTrue(Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)) < 30, "nearly grey: " + c);
			Assert.IsTrue(c.R < Red.R, "darker: " + c);
		}

		[TestMethod]
		public void Outlines_ShiftToo_AndKeepTheirDarkness()
		{
			var c = UnitColours.Recolour(DarkRed, 4);

			Assert.IsTrue(c.G > c.R, c.ToString());
			Assert.IsTrue(c.G <= 100, c.ToString());
		}

		[TestMethod]
		public void GreysWhitesAndTransparentPixels_AreKept()
		{
			Assert.AreEqual(Color.White, UnitColours.Recolour(Color.White, 4));
			Assert.AreEqual(new Color(128, 128, 128), UnitColours.Recolour(new Color(128, 128, 128), 3));
			Assert.AreEqual(Color.Black, UnitColours.Recolour(Color.Black, 3));
			Assert.AreEqual(Color.Transparent, UnitColours.Recolour(Color.Transparent, 5));
		}

		[TestMethod]
		public void Alpha_IsKept()
		{
			Assert.AreEqual(100, UnitColours.Recolour(new Color(214, 72, 40, 100), 4).A);
		}

		[TestMethod]
		public void EveryHue_ConvertsBackAndForth()
		{
			// Colour 3 only rotates the hue, so hues across the wheel exercise every branch.
			foreach (var c in new[] { new Color(255, 0, 0), new Color(255, 255, 0), new Color(0, 255, 0), new Color(0, 255, 255), new Color(0, 0, 255), new Color(255, 0, 255), new Color(200, 50, 120) })
			{
				var shifted = UnitColours.Recolour(c, 3);
				Assert.AreNotEqual(c, shifted, c.ToString());
				Assert.AreEqual(255, shifted.A);
			}
		}

		[TestMethod]
		public void ExtendSheet_AddsColours3To5FromColour1()
		{
			// A 2x4 sheet: 2 colours, 1 row per colour, each row 2 pixels tall.
			var red = Red;
			var blue = new Color(40, 80, 220);
			var pixels = new[] { red, Color.White, red, Color.Transparent, blue, blue, blue, blue };

			var extended = UnitColours.ExtendSheet(pixels, 2, 4, 1);

			Assert.AreEqual(2 * UnitColours.ExtendedHeight(4), extended.Length);
			Assert.AreEqual(10, UnitColours.ExtendedHeight(4));
			CollectionAssert.AreEqual(pixels, extended.Take(8).ToArray(), "colours 1 and 2 are copied");
			for (var colour = 3; colour <= 5; ++colour)
			{
				var row = extended.Skip((colour - 1) * 4).Take(4).ToArray();
				CollectionAssert.AreEqual(new[] { UnitColours.Recolour(red, colour), Color.White, UnitColours.Recolour(red, colour), Color.Transparent }, row, "colour " + colour);
			}
		}

		[TestMethod]
		public void ExtendSheet_KeepsSeveralRowsPerColourTogether()
		{
			// 1 pixel wide; 2 colours x 3 rows (side, front, back) of 1 pixel.
			var pixels = new[] { new Color(200, 0, 0), new Color(150, 0, 0), new Color(100, 0, 0), Color.Blue, Color.Blue, Color.Blue };

			var extended = UnitColours.ExtendSheet(pixels, 1, 6, 3);

			Assert.AreEqual(15, extended.Length);
			Assert.AreEqual(UnitColours.Recolour(pixels[1], 4), extended[3 * 3 + 1], "colour 4, front view");
		}

		[TestMethod]
		public void ExtendSheet_OnlyAddsTheColoursTheSheetLacks()
		{
			// 1 pixel wide, 1 row per colour: red, blue and hand-made yellow.
			var yellow = new Color(240, 220, 30);
			var pixels = new[] { Red, Color.Blue, yellow };

			var extended = UnitColours.ExtendSheet(pixels, 1, 3, 1, 3);

			Assert.AreEqual(5, extended.Length);
			Assert.AreEqual(5, UnitColours.ExtendedHeight(3, 3));
			Assert.AreEqual(yellow, extended[2], "the sheet's own yellow is kept");
			Assert.AreEqual(UnitColours.Recolour(Red, 4), extended[3]);
			Assert.AreEqual(UnitColours.Recolour(Red, 5), extended[4]);
		}

		[TestMethod]
		public void ExtendSheet_AFullSheet_IsUnchanged()
		{
			var pixels = new[] { Red, Color.Blue, Color.Yellow, Color.Green, Color.DimGray };

			CollectionAssert.AreEqual(pixels, UnitColours.ExtendSheet(pixels, 1, 5, 1, 5));
		}

		[TestMethod]
		public void ExtendSheet_RejectsBadColourCounts()
		{
			Assert.ThrowsExactly<ArgumentException>(() => UnitColours.ExtendSheet(new Color[1], 1, 1, 1, 1), "red alone isn't enough");
			Assert.ThrowsExactly<ArgumentException>(() => UnitColours.ExtendSheet(new Color[6], 1, 6, 1, 6));
		}

		[TestMethod]
		[DataRow(96, 192, 3, 2, DisplayName = "Big or small sheet today: 32-pixel sprites, side/up/down, red and blue")]
		[DataRow(72, 48, 1, 2, DisplayName = "Preview sheet today: 24-pixel sprites, one row per colour")]
		[DataRow(96, 480, 3, 5, DisplayName = "A big sheet with all five colours")]
		[DataRow(72, 72, 1, 3, DisplayName = "A preview sheet with yellow added")]
		public void ColoursIn_CountsTheColoursFromTheSize(int width, int height, int rowsPerColour, int colours)
		{
			Assert.AreEqual(colours, UnitColours.ColoursIn(width, height, rowsPerColour, 3));
		}

		[TestMethod]
		[DataRow(96, 200, 3, 3, DisplayName = "not a whole number of colours")]
		[DataRow(72, 24, 1, 3, DisplayName = "only red")]
		[DataRow(72, 144, 1, 3, DisplayName = "six colours")]
		[DataRow(95, 192, 3, 3, DisplayName = "width not a whole number of frames")]
		[DataRow(96, 192, 0, 3, DisplayName = "no rows")]
		[DataRow(96, 192, 3, 0, DisplayName = "no frames")]
		[DataRow(2, 192, 3, 3, DisplayName = "frames narrower than a pixel")]
		public void ColoursIn_RejectsSheetsThatDontFit(int width, int height, int rowsPerColour, int frames)
		{
			Assert.ThrowsExactly<ArgumentException>(() => UnitColours.ColoursIn(width, height, rowsPerColour, frames));
		}

		[TestMethod]
		public void EveryUnitSheet_HasRedAndBlue_SoTheRestCanBeMade()
		{
			// The sheets as they are in Content/Units: the game checks the same when it loads them.
			foreach (var folder in new[] { ("Big", 3), ("Small", 3), ("Preview", 1) })
				foreach (var file in UnitSpriteFiles.Names.Values.Distinct())
				{
					var (width, height) = PngSize(System.IO.Path.Combine(ContentUnits, folder.Item1, file + ".png"));
					var colours = UnitColours.ColoursIn(width, height, folder.Item2, 3);
					Assert.IsTrue(colours >= UnitColours.SheetColours, $"{folder.Item1}/{file}");
				}
		}

		private static readonly string ContentUnits = System.IO.Path.Combine(AppContext.BaseDirectory, "TestData", "Units");

		/// <summary>A PNG's size, from its header (width and height are bytes 16 to 23, big-endian).</summary>
		private static (int Width, int Height) PngSize(string path)
		{
			var header = new byte[24];
			using (var file = System.IO.File.OpenRead(path))
				file.ReadExactly(header);
			return (header[16] << 24 | header[17] << 16 | header[18] << 8 | header[19],
				header[20] << 24 | header[21] << 16 | header[22] << 8 | header[23]);
		}

		[TestMethod]
		public void ExtendSheet_RejectsBadSizes()
		{
			Assert.ThrowsExactly<ArgumentException>(() => UnitColours.ExtendSheet(new Color[5], 2, 4, 1));
			Assert.ThrowsExactly<ArgumentException>(() => UnitColours.ExtendSheet(new Color[6], 1, 6, 2), "6 rows can't be 2 colours x 2 rows");
			Assert.ThrowsExactly<ArgumentException>(() => UnitColours.ExtendSheet(new Color[6], 1, 6, 0));
		}
	}
}
