namespace TBS.Core.Players
{
	/// <summary>What can change about a player during a turn (#224), besides what they own.</summary>
	internal readonly record struct PlayerState(Player Player, int Money, bool Defeated, string DefeatReason);
}
