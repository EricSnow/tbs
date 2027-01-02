using System;
using System.Collections.Generic;
using System.Linq;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Session;

namespace TBS.UI
{
	/// <summary>
	/// The match rules chosen when starting a game (#209): the day limit (#234) and the capture
	/// limit (#235), each stepping through a few values, none to start with.
	/// </summary>
	internal sealed class MatchRuleChoices
	{
		/// <summary>The day limits offered, in the order the menu steps through them; null is none.</summary>
		internal static readonly int?[] DayLimits = { null, 10, 15, 20, 30 };

		/// <summary>The capture limits there are, in the order the menu steps through them; null is none.</summary>
		internal static readonly int?[] CaptureLimits = { null, 10, 15, 20, 25 };

		private int _dayLimit;
		private int _captureLimit;
		private IReadOnlyList<int?> _offeredCaptureLimits = CaptureLimits;

		/// <summary>The chosen day limit, or null for none.</summary>
		public int? DayLimit => DayLimits[_dayLimit];

		/// <summary>The menu line: "Day limit: None", "Day limit: 15", ...</summary>
		public string DayLimitLine => string.Format(Strings.Play_DayLimit, DayLimit?.ToString() ?? Strings.Play_DayLimitNone);

		/// <summary>Moves to the next day limit (or the previous one, for a negative step), wrapping at both ends.</summary>
		public void StepDayLimit(int step) => _dayLimit = Cycle.Step(_dayLimit, step, 0, DayLimits.Length - 1);

		/// <summary>The capture limits the chosen map allows, none first: see <see cref="ForMap"/>.</summary>
		public IReadOnlyList<int?> OfferedCaptureLimits => _offeredCaptureLimits;

		/// <summary>The chosen capture limit, or null for none.</summary>
		public int? CaptureLimit => _offeredCaptureLimits[_captureLimit];

		/// <summary>The menu line: "Capture limit: None", "Capture limit: 15", ...</summary>
		public string CaptureLimitLine => string.Format(Strings.Play_CaptureLimit, CaptureLimit?.ToString() ?? Strings.Play_CaptureLimitNone);

		/// <summary>Moves to the next capture limit offered (or the previous one, for a negative step), wrapping at both ends.</summary>
		public void StepCaptureLimit(int step) => _captureLimit = Cycle.Step(_captureLimit, step, 0, _offeredCaptureLimits.Count - 1);

		/// <summary>
		/// Offers only the capture limits the chosen map has enough buildings for (#235), as no side
		/// could ever reach a higher one. A choice the map doesn't allow becomes the highest it does.
		/// </summary>
		/// <param name="buildings">The map's buildings, indexed [y, x], or null when it couldn't be read: then every limit is offered.</param>
		public void ForMap(Building[,] buildings)
		{
			var count = buildings?.Cast<Building>().Count(b => b != null) ?? int.MaxValue;
			_offeredCaptureLimits = CaptureLimits.Where(limit => !(limit > count)).ToList();
			_captureLimit = Math.Min(_captureLimit, _offeredCaptureLimits.Count - 1);
		}

		/// <summary>The rules to start the game with.</summary>
		public MatchRules Rules => new MatchRules(DayLimit, CaptureLimit);
	}
}
