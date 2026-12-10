using System;
using System.Linq;

namespace TBS.AI
{
	/// <summary>
	/// Chooses a unit for the AI to buy at one of its free production buildings
	/// (issue #23).
	/// </summary>
	/// <remarks>
	/// <para>Part 1 chooses a <see cref="PurchasePriority"/> with the first of its
	/// <see cref="PurchaseRules"/> that applies (by default
	/// <see cref="PurchaseRules.BuiltIn"/>).</para>
	/// <para>Part 2 buys the most expensive affordable unit of that priority this
	/// building makes. If there is none (for example Air at a factory), it tries
	/// the rules' fallback priorities in order. None buys nothing.</para>
	/// <para>Units of the same price are ordered by <see cref="UnitOption.Attack"/>,
	/// then <see cref="UnitOption.Toughness"/>, then <see cref="UnitOption.Movement"/>
	/// (all highest first), then by name so the choice is always the same.</para>
	/// </remarks>
	public sealed class PurchaseDecision : IDecision<PurchaseRequest, PurchaseResponse>
	{
		/// <summary>The name this decision is registered under in <see cref="DecisionFactory"/>.</summary>
		public const string DecisionName = "Purchase";

		private readonly PurchaseRules _rules;

		/// <summary>A purchase decision that follows the rules built into the game.</summary>
		public PurchaseDecision()
			: this(PurchaseRules.BuiltIn)
		{
		}

		/// <summary>A purchase decision that follows other rules, such as ones read from a file.</summary>
		internal PurchaseDecision(PurchaseRules rules)
		{
			_rules = rules ?? throw new ArgumentNullException(nameof(rules));
		}

		/// <inheritdoc/>
		public string Name => DecisionName;

		/// <inheritdoc/>
		public PurchaseResponse Decide(PurchaseRequest request)
		{
			if (request == null)
				throw new ArgumentNullException(nameof(request));

			var (priority, why) = _rules.Choose(request);
			if (priority == PurchasePriority.None)
				return PurchaseResponse.Nothing(priority, why);

			foreach (var wanted in new[] { priority }.Concat(_rules.Fallback).Distinct())
			{
				var unit = request.Affordable
					.Where(o => o.Matches(wanted))
					.OrderByDescending(o => o.Price)
					.ThenByDescending(o => o.Attack)
					.ThenByDescending(o => o.Toughness)
					.ThenByDescending(o => o.Movement)
					.ThenBy(o => o.Type, StringComparer.Ordinal)
					.FirstOrDefault();
				if (unit != null)
					return PurchaseResponse.Buy(unit, priority,
						wanted == priority ? why : why + "; no " + priority + " unit here, so " + wanted);
			}
			return PurchaseResponse.Nothing(priority, why + "; nothing affordable at the " + request.Building);
		}
	}
}
