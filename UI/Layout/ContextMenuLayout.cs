using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace TBS.UI.Layout
{
	/// <summary>
	/// Where the battle's context menu and its entries are on screen. Clicks and drawing both
	/// use it, so the entry lit up is always the one a click chooses (#120).
	/// </summary>
	internal sealed class ContextMenuLayout
	{
		/// <summary>Height of an entry, in pixels.</summary>
		public const int RowHeight = 16;

		/// <summary>Space around the entries, in pixels.</summary>
		private const int Margin = 2;

		/// <summary>Space added to the longest label, in pixels.</summary>
		private const int LabelPadding = 2;

		/// <param name="anchor">Where the menu was opened on screen: its top-left corner, if it fits there.</param>
		/// <param name="labelWidths">The width of each entry's text, from top to bottom.</param>
		/// <param name="edgesWidth">The width of the left and right edge sprites together.</param>
		/// <param name="window">The window, which the menu stays inside.</param>
		public ContextMenuLayout(Point anchor, IReadOnlyList<int> labelWidths, int edgesWidth, Rectangle window)
		{
			if (labelWidths == null || labelWidths.Count == 0)
				throw new ArgumentException("A menu needs at least one entry.", nameof(labelWidths));

			MiddleWidth = labelWidths.Max() + LabelPadding;
			var rowWidth = MiddleWidth + edgesWidth;
			var size = new Point(rowWidth + Margin, RowHeight * labelWidths.Count + Margin);
			Position = BoardView.KeepInside(anchor, size, window);
			Rows = Enumerable.Range(0, labelWidths.Count)
				.Select(i => new Rectangle(Position.X + Margin, Position.Y + Margin + RowHeight * i, rowWidth, RowHeight))
				.ToList();
		}

		/// <summary>The menu's top-left corner.</summary>
		public Point Position { get; }

		/// <summary>The width between an entry's left and right edge sprites.</summary>
		public int MiddleWidth { get; }

		/// <summary>The part of each entry that reacts to the mouse, from top to bottom.</summary>
		public IReadOnlyList<Rectangle> Rows { get; }

		/// <summary>The index of the entry under the mouse, or -1.</summary>
		public int RowAt(Point mouse) => MenuPointer.IndexAt(mouse, Rows);
	}
}
