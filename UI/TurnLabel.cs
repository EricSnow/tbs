using TBS.Core.Localization;
using TBS.Core.Session;

namespace TBS.UI
{
	/// <summary>
	/// The day and whose turn it is, at the start of the top bar: with several people
	/// on one computer (#178), they need to see who should be playing.
	/// </summary>
	internal static class TurnLabel
	{
		/// <summary>For example "Day 3, Player 2's turn", or "Day 3/15, Player 2's turn" with a day limit (#234).</summary>
		public static string For(GameSession session) =>
			session.Rules.DayLimit is int limit
				? string.Format(Strings.Hud_DayOfLimitAndPlayer, session.Turn, limit, session.CurrentPlayerNumber)
				: string.Format(Strings.Hud_DayAndPlayer, session.Turn, session.CurrentPlayerNumber);
	}
}
