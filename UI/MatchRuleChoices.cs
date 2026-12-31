using TBS.Core.Localization;
using TBS.Core.Session;

namespace TBS.UI
{
	/// <summary>
	/// The match rules chosen when starting a game (#209): for now the day limit (#234), which
	/// steps through a few lengths, none to start with.
	/// </summary>
	internal sealed class MatchRuleChoices
	{
		/// <summary>The day limits offered, in the order the menu steps through them; null is none.</summary>
		internal static readonly int?[] DayLimits = { null, 10, 15, 20, 30 };

		private int _dayLimit;

		/// <summary>The chosen day limit, or null for none.</summary>
		public int? DayLimit => DayLimits[_dayLimit];

		/// <summary>The menu line: "Day limit: None", "Day limit: 15", ...</summary>
		public string DayLimitLine => string.Format(Strings.Play_DayLimit, DayLimit?.ToString() ?? Strings.Play_DayLimitNone);

		/// <summary>Moves to the next day limit (or the previous one, for a negative step), wrapping at both ends.</summary>
		public void StepDayLimit(int step) => _dayLimit = Cycle.Step(_dayLimit, step, 0, DayLimits.Length - 1);

		/// <summary>The rules to start the game with.</summary>
		public MatchRules Rules => new MatchRules(DayLimit);
	}
}
