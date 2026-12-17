using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// Makes unit sprite sheets for every player colour.
	/// </summary>
	/// <remarks>
	/// Unit sheets only have colours 1 (red) and 2 (blue), but buildings, and so
	/// players, have five: red, blue, yellow, green and dark grey. The missing
	/// colours are made from the red rows by swapping the team's red shades for
	/// matching ones (#73). Skin, glass, flames and greys aren't team colour, so
	/// they stay as drawn. A sheet that already has more colours keeps them.
	/// </remarks>
	internal static class UnitColours
	{
		/// <summary>Colours drawn in every unit sheet so far: red and blue.</summary>
		public const int SheetColours = 2;

		/// <summary>Colours a player can have (as for buildings).</summary>
		public const int Count = MapDocument.ColourCount;

		/// <summary>
		/// Each shade of red used as team colour in the unit art, lightest first, with
		/// its yellow, green and dark grey. New unit art should use these reds: any
		/// other shade is kept as it is.
		/// </summary>
		/// <remarks>
		/// The first seven shades come from the building sprites, so units match their
		/// buildings. Buildings have nothing as dark as a unit's shaded side, outline
		/// and shadow, so those are darker shades of the same hues.
		/// </remarks>
		private static readonly Dictionary<Color, Color[]> Palette = new Dictionary<Color, Color[]>
		{
			{ new Color(232, 184, 152), new[] { new Color(255, 247, 198), new Color(198, 255, 200), new Color(198, 181, 189) } },
			{ new Color(252, 168, 128), new[] { new Color(255, 247, 198), new Color(198, 255, 200), new Color(198, 181, 189) } },
			{ new Color(240, 144, 96), new[] { new Color(247, 222, 148), new Color(156, 247, 148), new Color(165, 148, 156) } },
			{ new Color(236, 92, 60), new[] { new Color(214, 189, 115), new Color(123, 214, 115), new Color(140, 123, 132) } },
			{ new Color(208, 96, 72), new[] { new Color(214, 189, 115), new Color(123, 214, 115), new Color(140, 123, 132) } },
			{ new Color(192, 72, 56), new[] { new Color(198, 173, 82), new Color(88, 198, 82), new Color(115, 99, 107) } },
			{ new Color(168, 48, 32), new[] { new Color(181, 156, 66), new Color(55, 165, 49), new Color(99, 74, 90) } },
			{ new Color(128, 48, 32), new[] { new Color(132, 108, 40), new Color(40, 120, 40), new Color(82, 66, 74) } },
			{ new Color(80, 40, 32), new[] { new Color(80, 64, 28), new Color(28, 72, 32), new Color(48, 38, 44) } },
			{ new Color(104, 28, 16), new[] { new Color(80, 64, 28), new Color(28, 72, 32), new Color(48, 38, 44) } }
		};

		/// <summary>
		/// A pixel of a red (colour 1) unit, in another player colour. Colours 1
		/// and 2 come from the sheet, so they are returned unchanged, as are shades
		/// that aren't team colour.
		/// </summary>
		public static Color Recolour(Color pixel, int colour)
		{
			if (colour <= SheetColours || !Palette.TryGetValue(pixel, out var shades))
				return pixel;
			return shades[colour - SheetColours - 1];
		}

		/// <summary>
		/// How many colours a sheet has, from its size: sprites are square, and
		/// <paramref name="frames"/> of them side by side make a row.
		/// </summary>
		/// <exception cref="ArgumentException">The sheet isn't a whole number of colours, or has fewer than <see cref="SheetColours"/> or more than <see cref="Count"/>.</exception>
		public static int ColoursIn(int width, int height, int rowsPerColour, int frames)
		{
			if (frames < 1 || rowsPerColour < 1 || width % frames != 0)
				throw new ArgumentException("The sheet width isn't a whole number of frames.", nameof(width));
			var colourHeight = width / frames * rowsPerColour;
			if (colourHeight == 0 || height % colourHeight != 0 || height / colourHeight < SheetColours || height / colourHeight > Count)
				throw new ArgumentException($"A {width}×{height} sheet isn't {SheetColours} to {Count} colours of {rowsPerColour} rows of {frames} square frames.", nameof(height));
			return height / colourHeight;
		}

		/// <summary>
		/// Adds the missing colours, up to <see cref="Count"/>, to a unit sheet.
		/// </summary>
		/// <param name="pixels">The sheet's pixels, row by row: <paramref name="sheetColours"/> colours, each <paramref name="rowsPerColour"/> sprite rows tall.</param>
		/// <param name="width">Width of the sheet in pixels.</param>
		/// <param name="height">Height of the sheet in pixels.</param>
		/// <param name="rowsPerColour">Sprite rows per colour (for example side, front and back views).</param>
		/// <param name="sheetColours">Colours already in the sheet (see <see cref="ColoursIn"/>), in player order: red, blue, then yellow, green and dark grey.</param>
		/// <returns>The pixels of a sheet with all <see cref="Count"/> colours, the same width and <see cref="ExtendedHeight"/> tall.</returns>
		public static Color[] ExtendSheet(Color[] pixels, int width, int height, int rowsPerColour, int sheetColours = SheetColours)
		{
			if (pixels.Length != width * height)
				throw new ArgumentException("The pixel count doesn't match the size.", nameof(pixels));
			if (sheetColours < SheetColours || sheetColours > Count)
				throw new ArgumentException($"A sheet has {SheetColours} to {Count} colours.", nameof(sheetColours));
			if (rowsPerColour < 1 || height % (sheetColours * rowsPerColour) != 0)
				throw new ArgumentException("The sheet height isn't a whole number of rows per colour.", nameof(rowsPerColour));

			var colourHeight = height / sheetColours;
			var result = new Color[width * ExtendedHeight(height, sheetColours)];
			Array.Copy(pixels, result, pixels.Length);
			for (var colour = sheetColours + 1; colour <= Count; ++colour)
			{
				var offset = (colour - 1) * colourHeight * width;
				for (var i = 0; i < colourHeight * width; ++i)
					result[offset + i] = Recolour(pixels[i], colour);
			}
			return result;
		}

		/// <summary>Height of a sheet once <see cref="ExtendSheet"/> has added the missing colours.</summary>
		public static int ExtendedHeight(int height, int sheetColours = SheetColours) => height / sheetColours * Count;
	}
}
