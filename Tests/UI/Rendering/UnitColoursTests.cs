using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class UnitColoursTests
	{
		private static readonly Color Red = new Color(192, 72, 56);

		/// <summary>The team's red shades in the original art, lightest first.</summary>
		private static readonly Color[] TeamReds =
		{
			new Color(232, 184, 152), new Color(240, 144, 96), new Color(208, 96, 72), new Color(192, 72, 56),
			new Color(168, 48, 32), new Color(128, 48, 32), new Color(80, 40, 32)
		};

		/// <summary>Shades in the red rows of the unit art that aren't team colour.</summary>
		private static readonly Color[] KeptShades =
		{
			// Whites and greys: metal, tyres, weapons.
			new Color(240, 240, 240), new Color(232, 232, 238), new Color(200, 184, 168), new Color(168, 168, 182),
			new Color(144, 136, 128), new Color(104, 88, 96), new Color(40, 36, 44),
			// Skin.
			new Color(248, 216, 128), new Color(216, 128, 80), new Color(136, 56, 48),
			// Glass, rotors and spray.
			new Color(168, 216, 224),
			// Flames.
			new Color(255, 236, 120), new Color(255, 160, 48), new Color(232, 72, 24),
			// A few stray pixels.
			new Color(136, 176, 120)
		};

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

			Assert.IsTrue(c.R > 180 && c.G > 150 && c.B < 100, c.ToString());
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
		[DataRow(3)]
		[DataRow(4)]
		[DataRow(5)]
		public void TeamShades_GetDarkerInTheSameOrder(int colour)
		{
			var brightness = TeamReds.Select(red => UnitColours.Recolour(red, colour)).Select(c => c.R + c.G + c.B).ToArray();

			for (var i = 1; i < brightness.Length; ++i)
				Assert.IsTrue(brightness[i] < brightness[i - 1], $"shade {i}: {string.Join(", ", brightness)}");
		}

		[TestMethod]
		public void ShadesThatArentTeamColour_AreKept()
		{
			foreach (var shade in KeptShades.Append(Color.Transparent))
				for (var colour = 1; colour <= UnitColours.Count; ++colour)
					Assert.AreEqual(shade, UnitColours.Recolour(shade, colour), "colour " + colour);
		}

		[TestMethod]
		public void EveryShadeInTheUnitSheets_IsSwappedOrKnownNotToBeTeamColour()
		{
			// Otherwise players 3 to 5 would have units with red patches.
			var unknown = new SortedSet<string>();
			foreach (var folder in new[] { "Big", "Small", "Preview" })
				foreach (var file in UnitSpriteFiles.Names.Values.Distinct())
				{
					var (width, height) = PngSize(Path.Combine(ContentUnits, folder, file + ".png"));
					var colours = UnitColours.ColoursIn(width, height, folder == "Preview" ? 1 : 3, 3);
					var red = BuiltPixels(Path.Combine("Units", folder, file), width, height).Take(width * height / colours);
					foreach (var shade in red.Distinct())
						if (shade != Color.Transparent && !KeptShades.Contains(shade) && UnitColours.Recolour(shade, 4) == shade)
							unknown.Add($"{shade} in {folder}/{file}");
				}

			Assert.AreEqual(0, unknown.Count, "Add these to the palette, or to KeptShades: " + string.Join("; ", unknown));
		}

		[TestMethod]
		[DataRow(3)]
		[DataRow(4)]
		[DataRow(5)]
		public void TheLighterTeamShades_AreTheBuildings(int colour)
		{
			const int width = 96, height = 240, colourHeight = 40; // neutral, then the five colours
			var building = new[] { "Airport", "City", "Factory", "Headquarter", "Port" }
				.SelectMany(file => BuiltPixels(Path.Combine("Buildings", file), width, height).Skip(colour * colourHeight * width).Take(colourHeight * width))
				.ToHashSet();

			foreach (var red in TeamReds.Take(5))
				Assert.IsTrue(building.Contains(UnitColours.Recolour(red, colour)), $"{red} becomes {UnitColours.Recolour(red, colour)}");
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
			var pixels = new[] { TeamReds[1], TeamReds[2], TeamReds[3], Color.Blue, Color.Blue, Color.Blue };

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
					var (width, height) = PngSize(Path.Combine(ContentUnits, folder.Item1, file + ".png"));
					var colours = UnitColours.ColoursIn(width, height, folder.Item2, 3);
					Assert.IsTrue(colours >= UnitColours.SheetColours, $"{folder.Item1}/{file}");
				}
		}

		private static readonly string ContentUnits = Path.Combine(AppContext.BaseDirectory, "TestData", "Units");

		/// <summary>
		/// A texture's pixels as the game loads them, from the built content: the
		/// content is neither compressed nor mipmapped, so an .xnb file ends with them.
		/// </summary>
		private static Color[] BuiltPixels(string asset, int width, int height)
		{
			var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Content", asset + ".xnb"));
			var start = bytes.Length - width * height * 4;
			return Enumerable.Range(0, width * height)
				.Select(i => start + i * 4)
				.Select(i => new Color(bytes[i], bytes[i + 1], bytes[i + 2], bytes[i + 3]))
				.ToArray();
		}

		/// <summary>A PNG's size, from its header (width and height are bytes 16 to 23, big-endian).</summary>
		private static (int Width, int Height) PngSize(string path)
		{
			var header = new byte[24];
			using (var file = File.OpenRead(path))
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
