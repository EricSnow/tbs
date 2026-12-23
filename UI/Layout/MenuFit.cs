using System;

namespace TBS.UI.Layout
{
	/// <summary>Makes a long menu fit in a small window, by drawing its entries smaller.</summary>
	internal static class MenuFit
	{
		/// <summary>Space kept free below the last entry.</summary>
		internal const int BottomMargin = 8;

		/// <summary>
		/// The scale to draw the entries of a menu at: 1 when they fit, or the largest
		/// that fits. Entries are never larger than normal.
		/// </summary>
		/// <param name="entries">How many entries are below each other.</param>
		/// <param name="lineHeight">An entry's height at scale 1.</param>
		/// <param name="firstY">The middle of the first entry.</param>
		/// <param name="viewportHeight">The window's height.</param>
		public static float Scale(int entries, int lineHeight, int firstY, int viewportHeight)
		{
			// Entries are placed by their middle, so half of the last one is below its position.
			var needed = (entries - 0.5f) * lineHeight;
			return Math.Clamp((viewportHeight - BottomMargin - firstY) / needed, 0.1f, 1);
		}
	}
}
