using System.Collections.Generic;
using System.Linq;
using TBS.Core.Localization;
using TBS.Core.Session;

namespace TBS.UI
{
	/// <summary>The text of each entry of a context menu, in the player's language.</summary>
	internal static class ContextMenuLabels
	{
		/// <summary>
		/// The labels from top to bottom: an action's name, or a unit's name and price in a build menu.
		/// "End turn" says how many units can still act (#152), when any can.
		/// </summary>
		/// <param name="menu">The menu shown.</param>
		/// <param name="readyUnits">How many of the player's units haven't moved yet (<see cref="GameSession.ReadyUnits"/>).</param>
		public static IReadOnlyList<string> For(ContextMenuRequest menu, int readyUnits) =>
			menu.Actions.Select(a => Label(menu, a, readyUnits)).ToList();

		private static string Label(ContextMenuRequest menu, string action, int readyUnits)
		{
			if (menu.Prices != null && menu.Prices.TryGetValue(action, out var price))
				return DisplayNames.Unit(action) + " - " + price + " €";
			return action == GameSession.ActionEndTurn ? EndTurn(readyUnits) : DisplayNames.Action(action);
		}

		private static string EndTurn(int readyUnits) => readyUnits switch
		{
			<= 0 => DisplayNames.Action(GameSession.ActionEndTurn),
			1 => Strings.Action_EndTurnOneReady,
			_ => string.Format(Strings.Action_EndTurnReady, readyUnits),
		};
	}
}
