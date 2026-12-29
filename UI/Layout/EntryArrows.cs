using System;
using Microsoft.Xna.Framework;

namespace TBS.UI.Layout
{
	/// <summary>
	/// Places the arrows on both sides of a menu entry that goes through a list (#223). They
	/// keep clear of the longest text the entry can show, so they stay under the mouse
	/// while the player clicks through the list.
	/// </summary>
	internal static class EntryArrows
	{
		/// <summary>Space between an arrow and the longest text.</summary>
		public const int Gap = 16;

		/// <summary>Space kept between an arrow and the edge of the window, even when a text is too long for it.</summary>
		public const int Margin = 8;

		/// <summary>How much wider the selected entry's text gets as it pulses.</summary>
		private const float Pulse = 1.1f;

		/// <summary>An arrow's bounds on screen.</summary>
		/// <param name="entry">The entry's bounds.</param>
		/// <param name="widest">The width of the longest text the entry can show.</param>
		/// <param name="arrow">The size of the arrow's picture.</param>
		/// <param name="windowWidth">The window's width.</param>
		/// <param name="step">Less than 0 for the left arrow, more for the right one.</param>
		public static Rectangle Bounds(Rectangle entry, int widest, Point arrow, int windowWidth, int step)
		{
			var distance = (int)Math.Ceiling(Math.Max(widest, entry.Width) * Pulse / 2) + Gap;
			var x = step < 0
				? Math.Max(Margin, entry.Center.X - distance - arrow.X)
				: Math.Min(windowWidth - Margin - arrow.X, entry.Center.X + distance);
			return new Rectangle(x, entry.Center.Y - arrow.Y / 2, arrow.X, arrow.Y);
		}
	}
}
