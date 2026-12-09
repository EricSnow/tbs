using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TBS.Core.Units;

namespace TBS.Core.Pathfinding
{
	/// <summary>
	/// Which unit is on each tile, built once per search so finding a tile's unit
	/// doesn't scan the whole units list (#12). When several units share a tile (cargo
	/// aboard a carrier), the first one in the list counts.
	/// </summary>
	internal sealed class UnitsByTile
	{
		private readonly Dictionary<Point, Unit> _units = new Dictionary<Point, Unit>();

		/// <param name="units">Units on the map; null for none.</param>
		internal UnitsByTile(IEnumerable<Unit> units)
		{
			if (units == null)
				return;
			foreach (var unit in units)
				_units.TryAdd(new Point((int)unit.Position.X, (int)unit.Position.Y), unit);
		}

		/// <summary>The unit on a tile, or null if there is none.</summary>
		internal Unit At(Point tile)
		{
			return _units.TryGetValue(tile, out var unit) ? unit : null;
		}
	}
}
