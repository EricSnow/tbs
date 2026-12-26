namespace TBS.AI
{
	/// <summary>
	/// One attack the AI could make (#176): one of its units on one enemy, from one tile. The
	/// game works out what it would do with its forecast; life is out of 100.
	/// </summary>
	/// <param name="Dealt">The life the target would lose, never more than it has left.</param>
	/// <param name="Taken">The life the attacker would lose, by the target firing first or back.</param>
	/// <param name="TargetLife">The life the target has now.</param>
	/// <param name="TargetPrice">What the target costs to buy.</param>
	/// <param name="AttackerPrice">What the attacker costs to buy.</param>
	public sealed record AttackOption(int Dealt, int Taken, int TargetLife, int TargetPrice, int AttackerPrice)
	{
		/// <summary>Whether the attacker's own attack destroys it (the Cruise Missile).</summary>
		public bool AttackerDestroyed { get; init; }

		/// <summary>Whether the target stands on the AI's own headquarters, so it may capture it.</summary>
		public bool TargetOnOwnHeadquarters { get; init; }

		/// <summary>Whether the attack would destroy the target.</summary>
		internal bool Destroys => Dealt > 0 && Dealt >= TargetLife;
	}
}
