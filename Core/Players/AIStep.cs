using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TBS.Core.Units;

namespace TBS.Core.Players
{
	/// <summary>
	/// One unit's part of an AI turn (#22): the unit that played and the way it
	/// went, so the game can show the move before playing the next unit.
	/// </summary>
	public sealed class AIStep
	{
		internal AIStep(Unit unit, IReadOnlyList<Point> path)
		{
			Unit = unit;
			Path = path;
		}

		/// <summary>
		/// The unit that played. It may have left the map since: destroyed, or aboard a carrier.
		/// </summary>
		public Unit Unit { get; }

		/// <summary>The tile the unit started from.</summary>
		public Point From => Path[0];

		/// <summary>
		/// The tiles the unit went through (#148), from <see cref="From"/> to where it stopped;
		/// just <see cref="From"/> if it stayed there.
		/// </summary>
		public IReadOnlyList<Point> Path { get; }
	}
}
