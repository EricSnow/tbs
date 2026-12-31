namespace TBS.Core.Session
{
	/// <summary>
	/// Extra ways for a game to end (#209), chosen before it starts and kept in saved games.
	/// Each limit is off when null.
	/// </summary>
	/// <param name="DayLimit">
	/// The last day played (#234): when the last player's turn of that day ends, the side with
	/// the most buildings wins, and a tie between the leaders is a draw.
	/// </param>
	/// <param name="CaptureLimit">The number of buildings a side wins with as soon as it owns them (#235).</param>
	public sealed record MatchRules(int? DayLimit = null, int? CaptureLimit = null)
	{
		/// <summary>No limits: a game ends only when a side is out, as it always has.</summary>
		public static MatchRules None { get; } = new MatchRules();
	}
}
