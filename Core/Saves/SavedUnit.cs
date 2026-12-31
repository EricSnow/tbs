using System.Collections.Generic;

namespace TBS.Core.Saves
{
	/// <summary>A unit in a <see cref="SavedGame"/>.</summary>
	/// <param name="Type">Unit type, as named in Units.json.</param>
	/// <param name="Owner">Number (1-based) of the player it belongs to.</param>
	/// <param name="X">Column, starting at 0.</param>
	/// <param name="Y">Row, starting at 0.</param>
	/// <param name="Life">Health from 1 to 100.</param>
	/// <param name="Ammo">Main weapon ammo left, or -1 without such a weapon.</param>
	/// <param name="Gas">Gas left.</param>
	/// <param name="Moved">Whether it is done for the turn.</param>
	/// <param name="Defending">Whether it is defending.</param>
	/// <param name="Cargo">Indexes in <see cref="SavedGame.Units"/> of the units aboard, in the order they boarded.</param>
	/// <param name="Rank">Its rank as a veteran (#210); 0 in files before version 4, which don't have it.</param>
	internal sealed record SavedUnit(
		string Type,
		int Owner,
		int X,
		int Y,
		int Life,
		int Ammo,
		int Gas,
		bool Moved,
		bool Defending,
		IReadOnlyList<int> Cargo,
		int Rank = 0);
}
