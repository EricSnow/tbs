using System.Collections.Generic;
using System.Linq;
using TBS.Core.Localization;
using TBS.Core.Session;

namespace TBS.UI
{
	/// <summary>The text of each entry of a context menu, in the player's language.</summary>
	internal static class ContextMenuLabels
	{
		/// <summary>The labels from top to bottom: an action's name, or a unit's name and price in a build menu.</summary>
		public static IReadOnlyList<string> For(ContextMenuRequest menu) =>
			menu.Actions
				.Select(a => menu.Prices != null && menu.Prices.TryGetValue(a, out var price)
					? DisplayNames.Unit(a) + " - " + price + " €"
					: DisplayNames.Action(a))
				.ToList();
	}
}
