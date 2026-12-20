using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Core.Pathfinding
{
	/// <summary>
	/// The tiles a unit goes through when it moves, to show the move (#148). Create it before
	/// the unit plays: an enemy the unit then destroys was still in its way.
	/// </summary>
	internal sealed class MoveRoute
	{
		private readonly AStar _search;
		private readonly Point _from;

		/// <param name="battlefield">The map the unit is on.</param>
		/// <param name="unit">The unit, on the tile it starts from.</param>
		internal MoveRoute(Battlefield battlefield, Unit unit)
		{
			_search = new AStar(battlefield, unit);
			_from = unit.Position;
		}

		/// <summary>
		/// The tiles of the cheapest route to a tile, both ends included; only the unit's own
		/// tile when it stays there. Without a route, it is the two ends: a straight line.
		/// </summary>
		internal IReadOnlyList<Point> To(Point destination)
		{
			if (destination == _from)
				return new[] { _from };
			var steps = _search.FindPath(_from, destination);
			return steps == null
				? new[] { _from, destination }
				: steps.Select(s => s.Position).Prepend(_from).ToArray();
		}
	}
}
