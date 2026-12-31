namespace TBS.Core.Units
{
	/// <summary>What one rank of a veteran unit gives it (#210), as read from Ranks.json.</summary>
	/// <param name="Attack">How much more damage the unit does, in percent.</param>
	/// <param name="Defense">How much less damage it takes, in percent.</param>
	internal readonly record struct RankBonus(int Attack, int Defense);
}
