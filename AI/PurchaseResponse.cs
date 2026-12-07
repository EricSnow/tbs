using System;
using TBS.Core.Units;

namespace TBS.AI
{
	/// <summary>What <see cref="PurchaseDecision"/> decided: a unit to buy, or nothing.</summary>
	public sealed class PurchaseResponse : DecisionResponse
	{
		private PurchaseResponse(bool hasAction, string reason, PurchasePriority priority, UnitOption unit)
			: base(hasAction, reason)
		{
			Priority = priority;
			Unit = unit;
		}

		/// <summary>The priority the rules chose (before any fallback).</summary>
		public PurchasePriority Priority { get; }

		/// <summary>The unit to buy, or null.</summary>
		public UnitOption Unit { get; }

		public static PurchaseResponse Buy(UnitOption unit, PurchasePriority priority, string reason) =>
			new PurchaseResponse(true, reason, priority, unit ?? throw new ArgumentNullException(nameof(unit)));

		public static PurchaseResponse Nothing(PurchasePriority priority, string reason) =>
			new PurchaseResponse(false, reason, priority, null);
	}
}
