namespace TBS.Core.Units
{
	/// <summary>
	/// How a fight between two units ends (#182): their lives afterwards, never below 0, and
	/// which of them fired its main weapon and so used one ammo. <see cref="Unit.Forecast"/>
	/// reports it and <see cref="Unit.Attack"/> carries it out, so the two always agree.
	/// </summary>
	/// <param name="AttackerLife">The attacker's life afterwards: 0 for a unit its own attack destroys.</param>
	/// <param name="TargetLife">The target's life afterwards.</param>
	/// <param name="AttackerUsedAmmo">Whether the attacker fired its main weapon.</param>
	/// <param name="TargetUsedAmmo">Whether the target fired its main weapon, first or back.</param>
	internal readonly record struct Exchange(int AttackerLife, int TargetLife, bool AttackerUsedAmmo, bool TargetUsedAmmo);
}
