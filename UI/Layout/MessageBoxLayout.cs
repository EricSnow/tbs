using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace TBS.UI.Layout
{
	/// <summary>
	/// Where a message box draws its background, text and buttons: the text, with a
	/// row of buttons under it, centred on the screen (#24).
	/// </summary>
	/// <param name="Box">The background.</param>
	/// <param name="Text">Top-left corner of the text.</param>
	/// <param name="Buttons">Each button's bounds, left to right.</param>
	internal sealed record MessageBoxLayout(Rectangle Box, Vector2 Text, IReadOnlyList<Rectangle> Buttons)
	{
		/// <summary>Space between the box's edge and its contents, left and right.</summary>
		public const int HorizontalPadding = 32;
		/// <summary>Space between the box's edge and its contents, top and bottom.</summary>
		public const int VerticalPadding = 16;
		/// <summary>Space around a button's label.</summary>
		public static readonly Point ButtonPadding = new Point(16, 4);
		/// <summary>Space between the text and the buttons, and between buttons.</summary>
		public const int Gap = 16;

		/// <summary>Lays out a box for a text and button labels of the given sizes.</summary>
		/// <param name="viewport">The screen's size.</param>
		/// <param name="textSize">The text's size.</param>
		/// <param name="labelSizes">Each button label's size; none for a box without buttons.</param>
		public static MessageBoxLayout Compute(Point viewport, Vector2 textSize, IReadOnlyList<Vector2> labelSizes)
		{
			var buttonSizes = labelSizes
				.Select(l => new Point((int)Math.Ceiling(l.X) + ButtonPadding.X * 2, (int)Math.Ceiling(l.Y) + ButtonPadding.Y * 2))
				.ToList();
			var rowWidth = buttonSizes.Sum(b => b.X) + Gap * Math.Max(0, buttonSizes.Count - 1);
			var rowHeight = buttonSizes.Count == 0 ? 0 : buttonSizes.Max(b => b.Y);

			var contentWidth = Math.Max((int)Math.Ceiling(textSize.X), rowWidth);
			var contentHeight = (int)Math.Ceiling(textSize.Y) + (rowHeight == 0 ? 0 : Gap + rowHeight);
			var box = new Rectangle(
				(viewport.X - contentWidth) / 2 - HorizontalPadding,
				(viewport.Y - contentHeight) / 2 - VerticalPadding,
				contentWidth + HorizontalPadding * 2,
				contentHeight + VerticalPadding * 2);

			var text = new Vector2(box.X + HorizontalPadding + (contentWidth - textSize.X) / 2, box.Y + VerticalPadding);
			var buttons = new List<Rectangle>();
			var x = box.X + HorizontalPadding + (contentWidth - rowWidth) / 2;
			var y = box.Bottom - VerticalPadding - rowHeight;
			foreach (var size in buttonSizes)
			{
				buttons.Add(new Rectangle(x, y + (rowHeight - size.Y) / 2, size.X, size.Y));
				x += size.X + Gap;
			}
			return new MessageBoxLayout(box, text, buttons);
		}
	}
}
