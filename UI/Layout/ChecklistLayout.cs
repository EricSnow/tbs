using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace TBS.UI.Layout
{
	/// <summary>
	/// Where a long list of entries goes when one column is too tall for the screen (#128):
	/// filled column by column, with the text as large as possible but never enlarged.
	/// </summary>
	internal sealed class ChecklistLayout
	{
		/// <summary>Space between columns, in pixels at full text size.</summary>
		public const int ColumnGap = 32;

		/// <param name="area">The part of the screen to fill; the list is centred in its width and starts at its top.</param>
		/// <param name="widestLabel">The width of the widest entry at full text size.</param>
		/// <param name="lineHeight">The height of an entry at full text size.</param>
		/// <param name="count">How many entries there are.</param>
		public ChecklistLayout(Rectangle area, float widestLabel, float lineHeight, int count)
		{
			if (count < 1)
				throw new ArgumentOutOfRangeException(nameof(count));

			// Ties go to the fewest columns, as OrderByDescending is stable.
			float ScaleWith(int columns) => Math.Min(1f, Math.Min(
				area.Width / (columns * (widestLabel + ColumnGap) - ColumnGap),
				area.Height / (RowsWith(columns, count) * lineHeight)));
			var columns = Enumerable.Range(1, count).OrderByDescending(ScaleWith).First();

			Rows = RowsWith(columns, count);
			Scale = ScaleWith(columns);
			var columnWidth = (widestLabel + ColumnGap) * Scale;
			var left = area.X + (area.Width - (columns * columnWidth - ColumnGap * Scale)) / 2;
			Positions = Enumerable.Range(0, count)
				.Select(i => new Vector2(left + i / Rows * columnWidth, area.Y + (i % Rows + 0.5f) * lineHeight * Scale))
				.ToList();
		}

		private static int RowsWith(int columns, int count) => (count + columns - 1) / columns;

		/// <summary>How much to scale the text, at most 1.</summary>
		public float Scale { get; }

		/// <summary>How many entries a full column has.</summary>
		public int Rows { get; }

		/// <summary>Where each entry goes: its left edge, and the middle of its height, as menu entries are drawn.</summary>
		public IReadOnlyList<Vector2> Positions { get; }

		/// <summary>
		/// The entry beside another one, <paramref name="step"/> columns to the right (or left when
		/// negative); the same entry when there is none.
		/// </summary>
		public int Beside(int index, int step)
		{
			var beside = index + step * Rows;
			return beside >= 0 && beside < Positions.Count ? beside : index;
		}
	}
}
