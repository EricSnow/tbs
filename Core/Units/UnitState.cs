using Microsoft.Xna.Framework;

namespace TBS.Core.Units
{
	/// <summary>What can change about a unit during a turn (#224), besides the units aboard it.</summary>
	internal readonly record struct UnitState(
		Unit Unit, Point Position, int Life, int Ammo, int Gas, bool Moved, bool Defending, int Rank, Unit Carrier);
}
