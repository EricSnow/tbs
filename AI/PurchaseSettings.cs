using System.Collections.Generic;

namespace TBS.AI
{
	/// <summary>
	/// The values <see cref="PurchaseDecision"/> works with, which the game can read
	/// from <c>Content/AI/Purchase.json</c> (#31). <see cref="BuiltIn"/> holds the
	/// values used when there is no file or it can't be used.
	/// </summary>
	internal sealed record PurchaseSettings
	{
		public static readonly PurchaseSettings BuiltIn = new PurchaseSettings();

		/// <summary>Buy a unit that can capture first, when the AI needs one (#50).</summary>
		public bool BuyCaptureUnits { get; init; } = true;

		/// <summary>Buy the most expensive unit whenever the AI can afford it.</summary>
		public bool BuyMostExpensiveWhenAffordable { get; init; } = true;

		/// <summary>
		/// Behind the strongest enemy by this many units or more in a grouping (at the
		/// start of the turn), the AI aims to get ahead rather than draw level (#97). At least 1.
		/// </summary>
		public int GetAheadWhenBehindBy { get; init; } = 2;

		/// <summary>How many units ahead it then aims to be. 0 means draw level.</summary>
		public int GetAheadBy { get; init; } = 1;

		/// <summary>Split the money between the units bought for one grouping, rather than buying the best one each time.</summary>
		public bool ShareMoney { get; init; } = true;

		/// <summary>Which grouping buys first when groupings want as many units: each category once.</summary>
		public IReadOnlyList<UnitCategory> TieOrder { get; init; } = new[] { UnitCategory.Land, UnitCategory.Air, UnitCategory.Sea };

		/// <summary>What to try, in order, when no free building makes the units a grouping needs.</summary>
		public IReadOnlyList<PurchasePriority> Fallback { get; init; } = new[] { PurchasePriority.Land, PurchasePriority.Any };
	}
}
