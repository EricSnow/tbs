using System;
using System.Collections.Generic;
using System.Linq;

namespace TBS.AI
{
	/// <summary>
	/// The rules <see cref="PurchaseDecision"/> follows (#31): an ordered list of
	/// <see cref="PurchaseRule"/>s, where the first that applies chooses the
	/// <see cref="PurchasePriority"/>, and the priorities to fall back to when a
	/// building makes no unit of the chosen one.
	/// </summary>
	internal sealed class PurchaseRules
	{
		/// <param name="rules">The rules, in the order they are checked. The last one must always apply, so a priority is always chosen.</param>
		/// <param name="fallback">Priorities tried in order when the building makes no affordable unit of the chosen one; never None.</param>
		/// <exception cref="ArgumentException">The rules or the fallback break one of those requirements.</exception>
		public PurchaseRules(IEnumerable<PurchaseRule> rules, IEnumerable<PurchasePriority> fallback)
		{
			Rules = (rules ?? throw new ArgumentNullException(nameof(rules))).ToList();
			Fallback = (fallback ?? throw new ArgumentNullException(nameof(fallback))).ToList();
			if (Rules.Count == 0)
				throw new ArgumentException("There must be at least one rule.", nameof(rules));
			if (Rules.Any(r => r == null || r.When == null || r.Reason == null))
				throw new ArgumentException("Every rule needs a condition and a reason.", nameof(rules));
			if (Rules[Rules.Count - 1].When != PurchaseCondition.Always)
				throw new ArgumentException("The last rule must have no conditions, so that a priority is always chosen.", nameof(rules));
			if (Fallback.Contains(PurchasePriority.None))
				throw new ArgumentException("None can't be a fallback: it never buys anything.", nameof(fallback));
		}

		/// <summary>The rules, in the order they are checked.</summary>
		public IReadOnlyList<PurchaseRule> Rules { get; }

		/// <summary>Priorities tried in order when the building makes no affordable unit of the chosen one.</summary>
		public IReadOnlyList<PurchasePriority> Fallback { get; }

		/// <summary>
		/// The rules built into the game (#23), used when there is no rules file:
		/// <list type="number">
		/// <item>If the AI can afford the most expensive unit its free buildings make: Any.</item>
		/// <item>If the AI has no units: Land if an enemy unit can capture (to defend
		/// the headquarters) or the enemies have land units; otherwise Air, then Sea,
		/// if the enemies have those; otherwise Land, so an AI with no units always
		/// tries to rebuild.</item>
		/// <item>Otherwise the first of Land, Air and Sea in which the enemies (all
		/// together) have more units than the AI; otherwise None.</item>
		/// </list>
		/// A building that makes no affordable unit of the priority tries Land, then Any.
		/// </summary>
		public static PurchaseRules BuiltIn { get; } = new PurchaseRules(
			new[]
			{
				new PurchaseRule(new PurchaseCondition { CanAffordMostExpensive = true }, PurchasePriority.Any, "can afford the most expensive unit"),
				new PurchaseRule(new PurchaseCondition { HasNoUnits = true, EnemyCanCapture = true }, PurchasePriority.Land, "no units, and an enemy can capture the headquarters"),
				new PurchaseRule(new PurchaseCondition { HasNoUnits = true, EnemiesHave = UnitCategory.Land }, PurchasePriority.Land, "no units, and the enemies have land units"),
				new PurchaseRule(new PurchaseCondition { HasNoUnits = true, EnemiesHave = UnitCategory.Air }, PurchasePriority.Air, "no units, and the enemies have air units"),
				new PurchaseRule(new PurchaseCondition { HasNoUnits = true, EnemiesHave = UnitCategory.Sea }, PurchasePriority.Sea, "no units, and the enemies have sea units"),
				new PurchaseRule(new PurchaseCondition { HasNoUnits = true }, PurchasePriority.Land, "no units on either side"),
				new PurchaseRule(new PurchaseCondition { OutnumberedIn = UnitCategory.Land }, PurchasePriority.Land, "outnumbered on land"),
				new PurchaseRule(new PurchaseCondition { OutnumberedIn = UnitCategory.Air }, PurchasePriority.Air, "outnumbered in the air"),
				new PurchaseRule(new PurchaseCondition { OutnumberedIn = UnitCategory.Sea }, PurchasePriority.Sea, "outnumbered at sea"),
				new PurchaseRule(PurchaseCondition.Always, PurchasePriority.None, "not outnumbered; saving money"),
			},
			new[] { PurchasePriority.Land, PurchasePriority.Any });

		/// <summary>The priority of the first rule that applies to a request, and why.</summary>
		public (PurchasePriority Priority, string Reason) Choose(PurchaseRequest request)
		{
			var rule = Rules.First(r => r.When.Holds(request));
			return (rule.Priority, rule.Reason);
		}
	}
}
