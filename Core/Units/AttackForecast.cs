namespace TBS.Core.Units
{
	/// <summary>
	/// What an attack would do to both units (#94), counting the target firing first or
	/// firing back. Life is out of 100, so these are also percentages of full life.
	/// </summary>
	/// <param name="Dealt">The life the target would lose, never more than it has left.</param>
	/// <param name="Taken">The life the attacker would lose: all of it for a unit its own attack destroys.</param>
	public readonly record struct AttackForecast(int Dealt, int Taken);
}
