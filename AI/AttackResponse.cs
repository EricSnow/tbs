namespace TBS.AI
{
	/// <summary>What <see cref="AttackDecision"/> decided: one of the attacks, or none.</summary>
	public sealed class AttackResponse : DecisionResponse
	{
		private AttackResponse(int? choice, long score, string reason)
			: base(choice.HasValue, reason)
		{
			Choice = choice;
			Score = score;
		}

		/// <summary>The index of the chosen attack in <see cref="AttackRequest.Options"/>, or null to attack nothing.</summary>
		public int? Choice { get; }

		/// <summary>The chosen attack's score; 0 when there is none.</summary>
		internal long Score { get; }

		internal static AttackResponse Attack(int choice, long score, string reason) => new AttackResponse(choice, score, reason);

		internal static AttackResponse Nothing(string reason) => new AttackResponse(null, 0, reason);
	}
}
