using System;
using System.Collections.Generic;
using System.Linq;

namespace TBS.AI
{
	/// <summary>
	/// The buying rules for one grouping of units: land, sea or air (#97). Each
	/// compares the AI with the strongest enemy in that grouping on its own, so the
	/// rules for one can change without touching the others.
	/// </summary>
	internal sealed class PurchaseGrouping
	{
		public static readonly PurchaseGrouping Land = new PurchaseGrouping(UnitCategory.Land, PurchasePriority.Land, "on land");
		public static readonly PurchaseGrouping Air = new PurchaseGrouping(UnitCategory.Air, PurchasePriority.Air, "in the air");
		public static readonly PurchaseGrouping Sea = new PurchaseGrouping(UnitCategory.Sea, PurchasePriority.Sea, "at sea");

		/// <summary>Every grouping, in the order that breaks ties.</summary>
		public static readonly IReadOnlyList<PurchaseGrouping> All = new[] { Land, Air, Sea };

		private PurchaseGrouping(UnitCategory category, PurchasePriority priority, string where)
		{
			Category = category;
			Priority = priority;
			Where = where;
		}

		public UnitCategory Category { get; }

		public PurchasePriority Priority { get; }

		/// <summary>Where these units fight, for reasons: "on land", "at sea", "in the air".</summary>
		public string Where { get; }

		/// <summary>
		/// How many more units of this grouping the AI wants this turn. Outnumbered by
		/// one at the start of the turn, it wants to draw level; by two or more, to
		/// outnumber the strongest enemy by one.
		/// </summary>
		/// <remarks>
		/// The target comes from the count at the start of the turn, so it doesn't
		/// drop to "draw level" halfway through the purchases.
		/// </remarks>
		public int Wanted(PurchaseRequest request) => Math.Max(0, Target(request) - request.Own[Category]);

		public string WhyBuy(PurchaseRequest request)
		{
			var why = "outnumbered " + Where + " (" + request.Own[Category] + " against " + request.Enemies[Category] + ")";
			return AimsToOutnumber(request) ? why + "; aiming for " + Target(request) : why;
		}

		/// <summary>Whether a free building makes units of this grouping.</summary>
		public bool CanBeMade(PurchaseRequest request) => request.FreeBuildingsFor(Category) > 0;

		/// <summary>
		/// The unit to buy next, when the AI wants <paramref name="wanted"/> more, or
		/// null when it can afford none. The money is shared between the units it
		/// can make this turn: the best unit within an equal share, or the cheapest
		/// if none fits a share.
		/// </summary>
		public UnitOption Choose(PurchaseRequest request, int wanted)
		{
			var units = request.Affordable.Where(o => o.Category == Category).ToList();
			var count = Math.Max(1, Math.Min(wanted, request.FreeBuildingsFor(Category)));
			var share = request.Money / count;
			return UnitRanking.Best(units.Where(o => o.Price <= share)) ?? UnitRanking.Cheapest(units);
		}

		public override string ToString() => Priority.ToString();

		private bool AimsToOutnumber(PurchaseRequest request)
		{
			var atStartOfTurn = request.Own[Category] - request.BoughtThisTurn[Category];
			return request.Enemies[Category] - atStartOfTurn >= 2;
		}

		private int Target(PurchaseRequest request) =>
			AimsToOutnumber(request) ? request.Enemies[Category] + 1 : request.Enemies[Category];
	}
}
