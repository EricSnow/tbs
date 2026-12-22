using Microsoft.Xna.Framework;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// Prepares a decoded picture for drawing (#139): magenta, which some of the art has
	/// as its background, becomes see-through, and colours are multiplied by their alpha,
	/// as <c>SpriteBatch</c> expects.
	/// </summary>
	internal static class ArtPixels
	{
		/// <summary>The colour that stands for "nothing here" in a picture.</summary>
		private static readonly Color Nothing = new Color(255, 0, 255);

		/// <summary>Prepares the pixels in place.</summary>
		/// <param name="pixels">Four bytes per pixel: red, green, blue and alpha.</param>
		public static void Prepare(byte[] pixels)
		{
			for (var i = 0; i + 3 < pixels.Length; i += 4)
			{
				var pixel = new Color(pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]);
				var alpha = pixel == Nothing ? 0 : pixel.A;
				pixels[i] = (byte)(pixel.R * alpha / 255);
				pixels[i + 1] = (byte)(pixel.G * alpha / 255);
				pixels[i + 2] = (byte)(pixel.B * alpha / 255);
				pixels[i + 3] = (byte)alpha;
			}
		}
	}
}
