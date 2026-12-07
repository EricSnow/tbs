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
		public void ExtendSheet_RejectsBadSizes()
		{
			Assert.ThrowsExactly<ArgumentException>(() => UnitColours.ExtendSheet(new Color[5], 2, 4, 1));
			Assert.ThrowsExactly<ArgumentException>(() => UnitColours.ExtendSheet(new Color[6], 1, 6, 2), "6 rows can't be 2 colours x 2 rows");
			Assert.ThrowsExactly<ArgumentException>(() => UnitColours.ExtendSheet(new Color[6], 1, 6, 0));
		}
	}
}
