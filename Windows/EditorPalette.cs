using System;
using System.Linq;
using Microsoft.Xna.Framework;

namespace TBS
{
	internal enum PaletteHit
	{
		None,
		Tab,
		Item,
		Owner,
		Life,
	}

	/// <summary>
	/// Layout of the map editor's tool palette: a bar along the bottom of the
	/// window with the tool tabs and the owner and health selectors on its first
	/// row, and the current tool's items (terrains, buildings or units) below,
	/// wrapping onto more rows. The map is fitted into the space above.
	/// </summary>
	internal sealed class EditorPalette
	{
		public const int Margin = 8;
		public const int Gap = 4;

		/// <summary>Size of one item button; icons are drawn centred in it.</summary>
		public static readonly Point ItemSize = new Point(40, 44);

		private EditorPalette(Rectangle bar, Rectangle[] tabs, Rectangle owner, Rectangle life, Rectangle[] items)
		{
			Bar = bar;
			Tabs = tabs;
			Owner = owner;
			Life = life;
			Items = items;
		}

		/// <summary>The whole bar.</summary>
		public Rectangle Bar { get; }

		public Rectangle[] Tabs { get; }

		/// <summary>The owner selector (click to cycle).</summary>
		public Rectangle Owner { get; }

		/// <summary>The unit health selector (click to lower, right-click to raise).</summary>
		public Rectangle Life { get; }

		/// <summary>The current tool's item buttons, in order.</summary>
		public Rectangle[] Items { get; }

		/// <summary>The window space left above the bar for the map.</summary>
		public Rectangle MapArea(Rectangle window) =>
			HudLayout.MapArea(window, 0, window.Bottom - Bar.Top);

		/// <summary>
		/// Lays out the palette.
		/// </summary>
		/// <param name="window">The window bounds.</param>
		/// <param name="tabWidths">Width of each tab's label.</param>
		/// <param name="ownerWidth">Width of the owner selector's label.</param>
		/// <param name="lifeWidth">Width of the health selector's label.</param>
		/// <param name="rowHeight">Height of the text row (tabs and selectors).</param>
		/// <param name="itemCount">Items of the current tool.</param>
		/// <param name="mostItems">Items of the tool with the most, so the bar keeps its height when switching tools.</param>
		public static EditorPalette Layout(Rectangle window, float[] tabWidths, float ownerWidth, float lifeWidth, int rowHeight, int itemCount, int mostItems)
		{
			var columns = Math.Max(1, (window.Width - 2 * Margin + Gap) / (ItemSize.X + Gap));
			var itemRows = Math.Max(1, (Math.Max(mostItems, itemCount) + columns - 1) / columns);
			var height = Margin + rowHeight + Gap + itemRows * (ItemSize.Y + Gap) - Gap + Margin;
			var bar = new Rectangle(window.Left, window.Bottom - height, window.Width, height);

			var top = bar.Top + Margin;
			var x = bar.Left + Margin;
			var tabs = new Rectangle[tabWidths.Length];
			for (var i = 0; i < tabWidths.Length; ++i)
			{
				var width = (int)Math.Ceiling(tabWidths[i]) + 2 * Gap;
				tabs[i] = new Rectangle(x, top, width, rowHeight);
				x += width + Gap;
			}

			var lifeW = (int)Math.Ceiling(lifeWidth) + 2 * Gap;
			var ownerW = (int)Math.Ceiling(ownerWidth) + 2 * Gap;
			var life = new Rectangle(bar.Right - Margin - lifeW, top, lifeW, rowHeight);
			var owner = new Rectangle(life.Left - Gap - ownerW, top, ownerW, rowHeight);

			var itemsTop = top + rowHeight + Gap;
			var items = Enumerable.Range(0, itemCount)
				.Select(i => new Rectangle(
					bar.Left + Margin + i % columns * (ItemSize.X + Gap),
					itemsTop + i / columns * (ItemSize.Y + Gap),
					ItemSize.X,
					ItemSize.Y))
				.ToArray();

			return new EditorPalette(bar, tabs, owner, life, items);
		}

		/// <summary>What is under a screen position: a tab, an item (with its index), a selector, or nothing.</summary>
		public (PaletteHit Hit, int Index) HitTest(Point position)
		{
			if (!Bar.Contains(position))
				return (PaletteHit.None, -1);
			for (var i = 0; i < Tabs.Length; ++i)
				if (Tabs[i].Contains(position))
					return (PaletteHit.Tab, i);
			for (var i = 0; i < Items.Length; ++i)
				if (Items[i].Contains(position))
					return (PaletteHit.Item, i);
			if (Owner.Contains(position))
				return (PaletteHit.Owner, -1);
			if (Life.Contains(position))
				return (PaletteHit.Life, -1);
			return (PaletteHit.None, -1);
		}
	}
}
