using System;
using System.Collections.Generic;
using System.Linq;

namespace TBS.AI
{
	/// <summary>
	/// Chooses a unit for the AI to buy at one of its free production buildings
	/// (issue #23).
	/// </summary>
	/// <remarks>
	/// <para>Part 0, first of all (#50): if the AI has no units that can capture, or
	/// fewer than there are buildings that aren't its own, and it bought none this
	/// turn or on its previous turn, it buys one here: the most expensive
	/// affordable one. If this building makes none it can afford, parts 1 and 2
	/// decide as usual.</para>
	/// <para>Part 1 chooses a <see cref="PurchasePriority"/>:</para>
	/// <list type="number">
	/// <item>If the AI can afford the most expensive unit its free buildings make: Any.</item>
	/// <item>If the AI has no units: Land if an enemy unit can capture (to defend
	/// the headquarters) or the enemies have land units; otherwise Air, then Sea,
	/// if the enemies have those; otherwise Land, so an AI with no units always
	/// tries to rebuild.</item>
	/// <item>If the AI has units: the first of Land, Air and Sea in which the
	/// enemies (all together) have more units than the AI; otherwise None.</item>
	/// </list>
	/// <para>Part 2 buys the most expensive affordable unit of that priority this
	/// building makes. If there is none (for example Air at a factory), it tries
	/// Land, then Any. None buys nothing.</para>
	/// <para>Units of the same price are ordered by <see cref="UnitOption.Attack"/>,
	/// then <see cref="UnitOption.Toughness"/>, then <see cref="UnitOption.Movement"/>
	/// (all highest first), then by name so the choice is always the same.</para>
	/// </remarks>
	public sealed class PurchaseDecision : IDecision<PurchaseRequest, PurchaseResponse>
	{
		/// <summary>The name this decision is registered under in <see cref="DecisionFactory"/>.</summary>
		public const string DecisionName = "Purchase";

		/// <inheritdoc/>
		public string Name => DecisionName;

		/// <inheritdoc/>
		public PurchaseResponse Decide(PurchaseRequest request)
		{
			if (request == null)
				throw new ArgumentNullException(nameof(request));

			var captureReason = WhyBuyACaptureUnit(request);
			if (captureReason != null)
			{
				var captureUnit = Best(request.Affordable.Where(o => o.Matches(PurchasePriority.Capture)));
				if (captureUnit != null)
					return PurchaseResponse.Buy(captureUnit, PurchasePriority.Capture, captureReason);
			}

			var (priority, why) = ChoosePriority(request);
			if (priority == PurchasePriority.None)
				return PurchaseResponse.Nothing(priority, why);

			foreach (var wanted in new[] { priority, PurchasePriority.Land, PurchasePriority.Any }.Distinct())
			{
				var unit = Best(request.Affordable.Where(o => o.Matches(wanted)));
				if (unit != null)
					return PurchaseResponse.Buy(unit, priority,
						wanted == priority ? why : why + "; no " + priority + " unit here, so " + wanted);
			}
			return PurchaseResponse.Nothing(priority, why + "; nothing affordable at the " + request.Building);
		}

		/// <summary>
		/// Part 0: why the AI should buy a unit that can capture first, or null when
		/// it shouldn't (#50).
		/// </summary>
		internal static string WhyBuyACaptureUnit(PurchaseRequest request)
		{
			if (request.BoughtCaptureUnitRecently)
				return null;
			if (request.CaptureUnits == 0)
				return "no units that can capture";
			if (request.CaptureUnits < request.CapturableBuildings)
				return "fewer units that can capture (" + request.CaptureUnits + ") than buildings to capture ("
					+ request.CapturableBuildings + ")";
			return null;
		}

		/// <summary>
		/// The unit to buy among <paramref name="units"/>: the most expensive, then by
		/// attack, toughness and movement (highest first), then by name; or null.
		/// </summary>
		private static UnitOption Best(IEnumerable<UnitOption> units) =>
			units
				.OrderByDescending(o => o.Price)
				.ThenByDescending(o => o.Attack)
				.ThenByDescending(o => o.Toughness)
				.ThenByDescending(o => o.Movement)
				.ThenBy(o => o.Type, StringComparer.Ordinal)
				.FirstOrDefault();

		/// <summary>Part 1: what kind of unit to buy, and why.</summary>
		internal static (PurchasePriority Priority, string Reason) ChoosePriority(PurchaseRequest request)
		{
			var most = request.MostExpensiveAvailable;
			if (most.HasValue && request.Money >= most.Value)
				return (PurchasePriority.Any, "can afford the most expensive unit");

			var own = request.Own;
			var enemies = request.Enemies;
			if (own.Total == 0)
			{
				if (request.EnemyCanCapture)
					return (PurchasePriority.Land, "no units, and an enemy can capture the headquarters");
				if (enemies.Land > 0)
					return (PurchasePriority.Land, "no units, and the enemies have land units");
				if (enemies.Air > 0)
					return (PurchasePriority.Air, "no units, and the enemies have air units");
				if (enemies.Sea > 0)
					return (PurchasePriority.Sea, "no units, and the enemies have sea units");
				return (PurchasePriority.Land, "no units on either side");
			}

			if (enemies.Land > own.Land)
				return (PurchasePriority.Land, "outnumbered on land");
			if (enemies.Air > own.Air)
				return (PurchasePriority.Air, "outnumbered in the air");
			if (enemies.Sea > own.Sea)
				return (PurchasePriority.Sea, "outnumbered at sea");
			return (PurchasePriority.None, "not outnumbered; saving money");
		}
	}
}
