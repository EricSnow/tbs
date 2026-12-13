using System;
using System.Collections.Generic;
using System.Linq;

namespace TBS.AI
{
	/// <summary>Orders the units the AI could buy.</summary>
	internal static class UnitRanking
	{
		/// <summary>
		/// The most expensive unit; at equal prices the hardest hitter, then the
		/// toughest, then the fastest, then by name so the choice never depends on order.
		/// </summary>
		public static UnitOption Best(IEnumerable<UnitOption> units) =>
			units
				.OrderByDescending(o => o.Price)
				.ThenByDescending(o => o.Attack)
				.ThenByDescending(o => o.Toughness)
				.ThenByDescending(o => o.Movement)
				.ThenBy(o => o.Type, StringComparer.Ordinal)
				.FirstOrDefault();

		/// <summary>The cheapest unit, with the same tie-breaks as <see cref="Best"/>.</summary>
		public static UnitOption Cheapest(IEnumerable<UnitOption> units) =>
			units
				.OrderBy(o => o.Price)
				.ThenByDescending(o => o.Attack)
				.ThenByDescending(o => o.Toughness)
				.ThenByDescending(o => o.Movement)
				.ThenBy(o => o.Type, StringComparer.Ordinal)
				.FirstOrDefault();
	}
}
