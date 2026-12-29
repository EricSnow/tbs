using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace TBS.UI.Layout
{
	/// <summary>
	/// Places the battle HUD in bars at the top and bottom of the window, and
	/// works out the space left for the map, so the HUD never covers the map.
	/// </summary>
	/// <remarks>
	/// The top bar shows the day on the left and each player's money on the right,
	/// wrapping onto more rows when the window is too narrow. The bottom bar holds
	/// the tile information box, the button to take back a move, the frame rate and
	/// the debug information.
	/// </remarks>
	internal static class HudLayout
	{
		/// <summary>Space between the window edge and the HUD text.</summary>
		public const int Margin = 8;

		/// <summary>Space between two players' money.</summary>
		public const int Gap = 24;

		/// <summary>Height of the bottom bar (the tile information box).</summary>
		public const int BottomBarHeight = 58;

		/// <summary>Space between the bars and the map.</summary>
		public const int MapPadding = 4;

		/// <summary>
		/// Lays out the top bar. The money of all players goes on the first row,
		/// right-aligned and after the day, as long as it fits; otherwise players
		/// continue on further rows, which use the full width.
		/// </summary>
		public static HudTopBar LayoutTopBar(int windowWidth, float dayWidth, IReadOnlyList<float> moneyWidths, int rowHeight)
		{
			var rows = new List<List<int>> { new List<int>() };
			var firstRowWidth = windowWidth - 2 * Margin - dayWidth - Gap;
			var used = 0f;
			for (var i = 0; i < moneyWidths.Count; ++i)
			{
				var row = rows[rows.Count - 1];
				var available = rows.Count == 1 ? firstRowWidth : windowWidth - 2 * Margin;
				var needed = moneyWidths[i] + (row.Count > 0 ? Gap : 0);
				if (row.Count > 0 && used + needed > available)
				{
					rows.Add(new List<int>());
					row = rows[rows.Count - 1];
					used = 0;
					needed = moneyWidths[i];
				}
				row.Add(i);
				used += needed;
			}

			var money = new Vector2[moneyWidths.Count];
			for (var r = 0; r < rows.Count; ++r)
			{
				var x = (float)(windowWidth - Margin);
				for (var k = rows[r].Count - 1; k >= 0; --k)
				{
					var i = rows[r][k];
					x -= moneyWidths[i];
					money[i] = new Vector2((float)Math.Floor(x), Margin + r * rowHeight);
					x -= Gap;
				}
			}

			var lines = moneyWidths.Count == 0 ? 1 : rows.Count;
			return new HudTopBar(new Vector2(Margin, Margin), money, 2 * Margin + lines * rowHeight);
		}

		/// <summary>
		/// Places the button of the bottom bar: at the right, in its upper half, because the
		/// frame rate goes below it.
		/// </summary>
		public static Rectangle BottomButton(Rectangle window, int width, int height) =>
			new Rectangle(window.Right - Margin - width, window.Bottom - BottomBarHeight + Margin / 2, width, height);

		/// <summary>The part of the window left for the map between the top and bottom bars.</summary>
		public static Rectangle MapArea(Rectangle window, int topBarHeight, int bottomBarHeight)
		{
			var top = window.Top + topBarHeight + MapPadding;
			var bottom = window.Bottom - bottomBarHeight - MapPadding;
			return new Rectangle(
				window.Left + MapPadding,
				top,
				Math.Max(1, window.Width - 2 * MapPadding),
				Math.Max(1, bottom - top));
		}
	}
}
