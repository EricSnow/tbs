using System;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// Makes unit sprite sheets for every player colour.
	/// </summary>
	/// <remarks>
	/// Unit sheets only have colours 1 (red) and 2 (blue), but buildings, and so
	/// players, have five: red, blue, yellow, green and dark grey. Until there is
	/// art for the others (#26), colours 3 to 5 are made from the red rows by
	/// shifting their hue, which keeps the shading and outlines.
	/// </remarks>
	internal static class UnitColours
	{
		/// <summary>Colours drawn in the unit sheets.</summary>
		public const int SheetColours = 2;

		/// <summary>Colours a player can have (as for buildings).</summary>
		public const int Count = MapDocument.ColourCount;

		/// <summary>Pixels less saturated than this (white highlights, greys) keep their colour.</summary>
		private const float MinSaturation = 0.15f;

		/// <summary>
		/// A pixel of a red (colour 1) unit, in another player colour. Colours 1
		/// and 2 come from the sheet, so they are returned unchanged.
		/// </summary>
		public static Color Recolour(Color pixel, int colour)
		{
			if (colour <= SheetColours || pixel.A == 0)
				return pixel;

			ToHsv(pixel, out var h, out var s, out var v);
			if (s < MinSaturation)
				return pixel;

			switch (colour)
			{
				case 3: // yellow
					h += 38f;
					v = Math.Min(1f, v * 1.15f);
					break;
				case 4: // green
					h += 105f;
					s *= 0.85f;
					break;
				default: // dark grey
					s *= 0.15f;
					v *= 0.7f;
					break;
			}
			return FromHsv(h, s, v, pixel.A);
		}

		/// <summary>
		/// Adds colours 3 to <see cref="Count"/> to a unit sheet.
		/// </summary>
		/// <param name="pixels">The sheet's pixels, row by row: <see cref="SheetColours"/> colours, each <paramref name="rowsPerColour"/> sprite rows tall.</param>
		/// <param name="width">Width of the sheet in pixels.</param>
		/// <param name="height">Height of the sheet in pixels.</param>
		/// <param name="rowsPerColour">Sprite rows per colour (for example side, front and back views).</param>
		/// <returns>The pixels of a sheet with all <see cref="Count"/> colours, the same width and <see cref="ExtendedHeight"/> tall.</returns>
		public static Color[] ExtendSheet(Color[] pixels, int width, int height, int rowsPerColour)
		{
			if (pixels.Length != width * height)
				throw new ArgumentException("The pixel count doesn't match the size.", nameof(pixels));
			if (rowsPerColour < 1 || height % (SheetColours * rowsPerColour) != 0)
				throw new ArgumentException("The sheet height isn't a whole number of rows per colour.", nameof(rowsPerColour));

			var colourHeight = height / SheetColours;
			var result = new Color[width * ExtendedHeight(height)];
			Array.Copy(pixels, result, pixels.Length);
			for (var colour = SheetColours + 1; colour <= Count; ++colour)
			{
				var offset = (colour - 1) * colourHeight * width;
				for (var i = 0; i < colourHeight * width; ++i)
					result[offset + i] = Recolour(pixels[i], colour);
			}
			return result;
		}

		/// <summary>Height of a sheet once <see cref="ExtendSheet"/> has added the missing colours.</summary>
		public static int ExtendedHeight(int height) => height / SheetColours * Count;

		private static void ToHsv(Color c, out float h, out float s, out float v)
		{
			float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
			var max = Math.Max(r, Math.Max(g, b));
			var min = Math.Min(r, Math.Min(g, b));
			var delta = max - min;
			v = max;
			s = max == 0 ? 0 : delta / max;
			if (delta == 0)
				h = 0;
			else if (max == r)
				h = 60f * ((g - b) / delta % 6f);
			else if (max == g)
				h = 60f * ((b - r) / delta + 2f);
			else
				h = 60f * ((r - g) / delta + 4f);
		}

		private static Color FromHsv(float h, float s, float v, byte alpha)
		{
			h = ((h % 360f) + 360f) % 360f;
			var c = v * s;
			var x = c * (1 - Math.Abs(h / 60f % 2 - 1));
			var m = v - c;
			float r, g, b;
			if (h < 60) { r = c; g = x; b = 0; }
			else if (h < 120) { r = x; g = c; b = 0; }
			else if (h < 180) { r = 0; g = c; b = x; }
			else if (h < 240) { r = 0; g = x; b = c; }
			else if (h < 300) { r = x; g = 0; b = c; }
			else { r = c; g = 0; b = x; }
			return new Color((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255), alpha);
		}
	}
}
