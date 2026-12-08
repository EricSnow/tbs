using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace TBS.UI.Layout
{
	/// <summary>
	/// Finds the menu item (an entry or a button) under the mouse, so menus can be
	/// used with it (#24).
	/// </summary>
	internal sealed class MenuPointer
	{
		private Point? _last;

		/// <summary>
		/// The item the mouse has just moved onto, or null. A mouse that hasn't moved
		/// counts as not hovering, so it doesn't fight the arrow keys.
		/// </summary>
		/// <param name="mouse">The mouse position; negative when the window isn't active.</param>
		/// <param name="items">Each item's bounds on screen.</param>
		public int? Hover(Point mouse, IReadOnlyList<Rectangle> items)
		{
			var moved = _last.HasValue && _last.Value != mouse;
			_last = mouse;
			if (!moved)
				return null;
			var index = IndexAt(mouse, items);
			return index < 0 ? null : index;
		}

		/// <summary>The index of the item under a point, or -1.</summary>
		public static int IndexAt(Point point, IReadOnlyList<Rectangle> items)
		{
			for (var i = 0; i < items.Count; ++i)
				if (items[i].Contains(point))
					return i;
			return -1;
		}

		/// <summary>
		/// A menu entry's bounds: its text is drawn from <paramref name="position"/>,
		/// centred vertically on it.
		/// </summary>
		public static Rectangle EntryBounds(Vector2 position, int width, int height) =>
			new Rectangle((int)position.X, (int)(position.Y - height / 2f), width, height);
	}
}
