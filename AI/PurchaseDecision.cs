using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace TBS.AI
{
	/// <summary>
	/// Chooses the AI's next purchase this turn, and the building type to make it
	/// at (issues #23 and #97). The game asks again after each purchase, until the
	/// answer is to buy nothing.
	/// </summary>
	/// <remarks>
	/// <list type="number">
	/// <item>Units that can capture (#50): if the AI has none, or fewer than there
	/// are buildings that aren't its own, and it bought none this turn or on its
	/// previous turn, it buys the most expensive affordable one.</item>
	/// <item>If the AI can afford the most expensive unit its free buildings make,
	/// it buys it.</item>
	/// <item>Groupings (<see cref="PurchaseGrouping"/>): land, air and sea are each
	/// compared with the strongest enemy player in that grouping. Outnumbered ones
	/// go first, the one that wants the most units first; ties go land, air, sea. An
	/// AI with no units buys land first if an enemy can capture its headquarters,
	/// and one land unit if nobody has any.</item>
	/// <item>Outnumbered by one, the AI draws level with the best unit it can
	/// afford. Outnumbered by two or more, it aims to outnumber that enemy by one,
	/// sharing its money between as many units as its free buildings can make.</item>
	/// <item>A grouping no free building makes is skipped, so its money isn't spent
	/// elsewhere by mistake. If no other grouping can buy anything, the AI buys the
	/// best land unit, or failing that any unit.</item>
	/// <item>Otherwise it saves its money.</item>
	/// </list>
	/// <para>The numbers and orders in these rules come from <see cref="PurchaseSettings"/>,
	/// which the game can read from a file (#31); the values above are the built-in ones.</para>
	/// <para>Units of the same price are ordered by <see cref="UnitOption.Attack"/>,
	/// then <see cref="UnitOption.Toughness"/>, then <see cref="UnitOption.Movement"/>
	/// (all highest first), then by name so the choice is always the same.</para>
	/// <para>Each decision is logged at <see cref="LogLevel.Debug"/> with what it was
	/// based on, so a surprising purchase can be explained from the log (#88).</para>
	/// </remarks>
	public sealed class PurchaseDecision : IDecision<PurchaseRequest, PurchaseResponse>
	{
		/// <summary>The name this decision is registered under in <see cref="DecisionFactory"/>.</summary>
		public const string DecisionName = "Purchase";

		/// <summary>A purchase decision with the built-in settings.</summary>
		public PurchaseDecision()
			: this(PurchaseSettings.BuiltIn)
		{
		}

		/// <param name="settings">The numbers and orders the rules use.</param>
		/// <param name="log">Where each decision is logged, or null for nowhere.</param>
		internal PurchaseDecision(PurchaseSettings settings, ILogger<PurchaseDecision> log = null)
		{
			Settings = settings ?? throw new ArgumentNullException(nameof(settings));
			_log = log ?? NullLogger<PurchaseDecision>.Instance;
		}

		private readonly ILogger<PurchaseDecision> _log;

		internal PurchaseSettings Settings { get; }

		/// <inheritdoc/>
		public string Name => DecisionName;

		/// <inheritdoc/>
		public PurchaseResponse Decide(PurchaseRequest request)
		{
			if (request == null)
				throw new ArgumentNullException(nameof(request));

			var response = Choose(request);
			Log(request, response);
			return response;
		}

		/// <summary>Logs a decision with the parts of the request the rules look at.</summary>
		private void Log(PurchaseRequest request, PurchaseResponse response)
		{
			// The message is only built when someone reads it: the AI decides often.
			if (!_log.IsEnabled(LogLevel.Debug))
				return;
			_log.LogDebug(
				"Purchase: {Choice} ({Reason}). Money {Money}; free buildings: {FreeBuildings}; own units: {Own}; "
				+ "strongest enemy: {Enemies}; bought this turn: {BoughtThisTurn}; units that can capture: {CaptureUnits} "
				+ "for {CapturableBuildings} buildings to capture.",
				response.Unit == null ? "buy nothing" : "buy " + response.Unit.Type + " at a " + response.Unit.Building,
				response.Reason,
				request.Money,
				request.FreeBuildings.Count == 0 ? "none" : string.Join(", ", request.FreeBuildings),
				Describe(request.Own),
				Describe(request.Enemies),
				Describe(request.BoughtThisTurn),
				request.CaptureUnits,
				request.CapturableBuildings);
		}

		private static string Describe(UnitCounts counts) =>
			counts.Land + " land, " + counts.Sea + " sea, " + counts.Air + " air";

		/// <summary>The rules in the remarks above, without logging.</summary>
		private PurchaseResponse Choose(PurchaseRequest request)
		{
			var captureReason = Settings.BuyCaptureUnits ? WhyBuyACaptureUnit(request) : null;
			if (captureReason != null)
			{
				var captureUnit = UnitRanking.Best(request.Affordable.Where(o => o.Matches(PurchasePriority.Capture)));
				if (captureUnit != null)
					return PurchaseResponse.Buy(captureUnit, PurchasePriority.Capture, captureReason);
			}

			var most = request.MostExpensiveAvailable;
			if (Settings.BuyMostExpensiveWhenAffordable && most.HasValue && request.Money >= most.Value)
				return PurchaseResponse.Buy(UnitRanking.Best(request.Affordable), PurchasePriority.Any, "can afford the most expensive unit");

			var plan = Plan(request, Settings);
			if (plan.Count == 0)
				return PurchaseResponse.Nothing(PurchasePriority.None, "not outnumbered; saving money");

			var notMade = new List<PurchasePlanStep>();
			foreach (var step in plan)
			{
				if (!step.Grouping.CanBeMade(request))
				{
					notMade.Add(step);
					continue;
				}
				var unit = step.Grouping.Choose(request, step.Wanted, Settings);
				if (unit != null)
					return PurchaseResponse.Buy(unit, step.Grouping.Priority, step.Why);
			}

			if (notMade.Count > 0)
			{
				var step = notMade[0];
				foreach (var fallback in Settings.Fallback)
				{
					var unit = UnitRanking.Best(request.Affordable.Where(o => o.Matches(fallback)));
					if (unit != null)
						return PurchaseResponse.Buy(unit, step.Grouping.Priority,
							step.Why + "; no free building makes " + step.Grouping + " units, so " + fallback);
				}
			}
			return PurchaseResponse.Nothing(plan[0].Grouping.Priority, plan[0].Why + "; nothing affordable");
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

		/// <summary>The groupings that want units, in the order they buy them.</summary>
		internal static IReadOnlyList<PurchasePlanStep> Plan(PurchaseRequest request, PurchaseSettings settings)
		{
			// OrderByDescending is stable, so ties keep the settings' tie order.
			var plan = settings.TieOrder
				.Select(PurchaseGrouping.For)
				.Select(g => new PurchasePlanStep(g, g.Wanted(request, settings), g.WhyBuy(request, settings)))
				.Where(step => step.Wanted > 0)
				.OrderByDescending(step => step.Wanted)
				.ToList();

			if (request.Own.Total == 0)
			{
				var land = PurchaseGrouping.Land;
				if (request.EnemyCanCapture)
				{
					plan.RemoveAll(step => step.Grouping == land);
					plan.Insert(0, new PurchasePlanStep(land, Math.Max(1, land.Wanted(request, settings)), "no units, and an enemy can capture the headquarters"));
				}
				else if (plan.Count == 0)
					plan.Add(new PurchasePlanStep(land, 1, "no units on either side"));
			}
			return plan;
		}
	}
}
