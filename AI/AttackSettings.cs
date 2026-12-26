namespace TBS.AI
{
	/// <summary>
	/// The values <see cref="AttackDecision"/> works with (#176). <see cref="BuiltIn"/> holds
	/// the values used when there is no settings file or it can't be used.
	/// </summary>
	internal sealed record AttackSettings
	{
		public static readonly AttackSettings BuiltIn = new AttackSettings();

		/// <summary>
		/// What destroying a unit is worth on top of the damage, in percent of its price: a
		/// unit gone can't hit back. 20 played best when the issue was measured.
		/// </summary>
		public int DestroyBonus { get; init; } = 20;

		/// <summary>
		/// What an attack must gain, in money, before the AI makes it: the value it destroys
		/// less the value it loses must be more than this. 0 means any attack that gains more
		/// than it costs.
		/// </summary>
		public int MinimumGain { get; init; }
	}
}
