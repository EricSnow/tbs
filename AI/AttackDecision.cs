using System;

namespace TBS.AI
{
	/// <summary>
	/// Chooses which attack one AI unit makes, if any (#176), scoring each in money: the value
	/// it destroys less the value it loses to the counter-attack.
	/// </summary>
	/// <remarks>
	/// <list type="number">
	/// <item>An enemy on the AI's own headquarters may capture it, so attacking it comes first,
	/// whatever the counter-attack costs, as long as it does some damage. Among such attacks the
	/// score leaves out the cost.</item>
	/// <item>Otherwise the score is the damage done × the target's price, less the damage taken
	/// × the attacker's price, plus <see cref="AttackSettings.DestroyBonus"/>% of the target's
	/// price when the attack destroys it. Life is out of 100, so the score is 100 times the
	/// money gained. The AI attacks only when it gains more than
	/// <see cref="AttackSettings.MinimumGain"/>.</item>
	/// <item>A unit its own attack destroys (the Cruise Missile) keeps its own rule: it scores
	/// the value it destroys, and attacks only a target worth at least half its own price,
	/// for a value of at least <see cref="MissileMinimumValue"/>, so it isn't wasted.</item>
	/// </list>
	/// <para>Of attacks with the same score, the first in the request wins, so the AI stays predictable.</para>
	/// </remarks>
	public sealed class AttackDecision : IDecision<AttackRequest, AttackResponse>
	{
		/// <summary>The name this decision is registered under in <see cref="DecisionFactory"/>.</summary>
		public const string DecisionName = "Attack";

		/// <summary>
		/// The least value (damage × price) a Cruise Missile attacks for: 10% of a 10,000 unit,
		/// the threshold it had before #176.
		/// </summary>
		internal const long MissileMinimumValue = 1000;

		/// <summary>An attack decision with the built-in settings.</summary>
		public AttackDecision()
			: this(AttackSettings.BuiltIn)
		{
		}

		/// <param name="settings">The numbers the rules use.</param>
		internal AttackDecision(AttackSettings settings)
		{
			Settings = settings ?? throw new ArgumentNullException(nameof(settings));
		}

		internal AttackSettings Settings { get; }

		/// <inheritdoc/>
		public string Name => DecisionName;

		/// <inheritdoc/>
		public AttackResponse Decide(AttackRequest request)
		{
			if (request == null)
				throw new ArgumentNullException(nameof(request));

			(int Index, bool Headquarters, long Score)? best = null;
			for (var i = 0; i < request.Options.Count; i++)
			{
				var option = request.Options[i];
				var headquarters = DefendsHeadquarters(option);
				var score = headquarters ? Value(option) : Score(option);
				if (!headquarters && !IsWorthIt(option, score))
					continue;
				if (best == null || (headquarters, score).CompareTo((best.Value.Headquarters, best.Value.Score)) > 0)
					best = (i, headquarters, score);
			}

			if (best == null)
				return AttackResponse.Nothing(request.Options.Count == 0 ? "no enemy in reach" : "no attack worth making");
			var reason = best.Value.Headquarters ? "an enemy is on the headquarters" : "the best trade";
			return AttackResponse.Attack(best.Value.Index, best.Value.Score, reason);
		}

		/// <summary>Whether the attack is on an enemy that may capture the headquarters, and does something.</summary>
		private static bool DefendsHeadquarters(AttackOption option) => option.TargetOnOwnHeadquarters && option.Dealt > 0;

		/// <summary>The value the attack destroys, with the bonus for destroying the target.</summary>
		private long Value(AttackOption option) =>
			(long)option.Dealt * option.TargetPrice + (option.Destroys ? (long)Settings.DestroyBonus * option.TargetPrice : 0);

		/// <summary>The attack's score: for a missile the value it destroys, else that value less the value lost.</summary>
		private long Score(AttackOption option) =>
			option.AttackerDestroyed
				? (long)option.Dealt * option.TargetPrice
				: Value(option) - (long)option.Taken * option.AttackerPrice;

		/// <summary>Whether an attack that doesn't defend the headquarters is worth making.</summary>
		private bool IsWorthIt(AttackOption option, long score) =>
			option.AttackerDestroyed
				? option.TargetPrice * 2L >= option.AttackerPrice && score >= MissileMinimumValue
				: score > Settings.MinimumGain * 100L;
	}
}
