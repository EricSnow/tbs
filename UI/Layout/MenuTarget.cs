using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace TBS.UI.Layout
{
	/// <summary>Something in a menu that the mouse can point at: an entry, or an arrow beside one (#223).</summary>
	/// <param name="Bounds">Where it is on screen.</param>
	/// <param name="Entry">The entry's index in the menu.</param>
	/// <param name="Step">What a click changes the entry by: -1 or 1 for an arrow, 0 for the entry itself.</param>
	internal readonly record struct MenuTarget(Rectangle Bounds, int Entry, int Step)
	{
		/// <summary>
		/// Everything in a menu that the mouse can point at. The arrows come first, so they
		/// win over a text so long that it runs under them.
		/// </summary>
		/// <param name="entries">Each entry's bounds.</param>
		/// <param name="arrows">The arrows beside the entries that have them.</param>
		public static IReadOnlyList<MenuTarget> All(IEnumerable<Rectangle> entries, IEnumerable<MenuTarget> arrows) =>
			arrows.Concat(entries.Select((bounds, index) => new MenuTarget(bounds, index, 0))).ToList();
	}
}
