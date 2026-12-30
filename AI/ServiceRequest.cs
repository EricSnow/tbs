namespace TBS.AI
{
	/// <summary>Everything <see cref="ServiceDecision"/> needs to know about one unit.</summary>
	/// <param name="Life">The unit's life, from 1 to 100.</param>
	/// <param name="OutOfAmmo">Whether its main weapon has no shots left, even if it has another weapon.</param>
	public sealed record ServiceRequest(int Life, bool OutOfAmmo);
}
