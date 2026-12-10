using Microsoft.Xna.Framework;
using TBS.Core.Units;

namespace TBS.Core.Players
{
	/// <summary>
	/// One unit's part of an AI turn (#22): the unit that played and the tile it
	/// started from, so the game can show the move before playing the next unit.
	/// </summary>
	public sealed class AIStep
	{
		internal AIStep(Unit unit, Vector2 from)
		{
			Unit = unit;
			From = from;
		}

		/// <summary>
		/// The unit that played. It may have left the map since: destroyed, or aboard a carrier.
		/// </summary>
		public Unit Unit { get; }

		/// <summary>The tile the unit started from.</summary>
		public Vector2 From { get; }
	}
}
