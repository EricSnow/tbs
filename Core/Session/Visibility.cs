using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Core.Session
{
	/// <summary>
	/// What one side sees in a fog-of-war game (#185): the tiles within vision of its units
	/// and its own buildings, and which enemy units stand on them. Teams share what they see.
	/// A snapshot: work it out again once anything has moved.
	/// </summary>
	internal sealed class Visibility
	{
		private readonly Battlefield _battlefield;
		private readonly Player _viewer;
		private readonly bool[,] _seen;

		/// <param name="battlefield">The map and everything on it.</param>
		/// <param name="viewer">The player who is looking; their allies' units and buildings see for them too.</param>
		internal Visibility(Battlefield battlefield, Player viewer)
		{
			_battlefield = battlefield;
			_viewer = viewer;
			_seen = new bool[battlefield.Height, battlefield.Width];
			foreach (var unit in battlefield.Units.Where(u => viewer.IsFriendOf(u.Player)))
				SeeAround(unit.Position, unit.VisionDistance);
			foreach (var building in battlefield.AllBuildings.Where(b => viewer.IsFriendOf(b.Player)))
				SeeAround(building.Position, 0);
		}

		/// <summary>Whether the side sees a tile; a tile off the map is never seen.</summary>
		internal bool Sees(Point tile) => _battlefield.Contains(tile) && _seen[tile.Y, tile.X];

		/// <summary>
		/// Whether the side sees a unit. Its own and its allies' always. An enemy only on a
		/// seen tile of the map, not aboard a carrier; and on terrain that hides (a wood, ruins,
		/// mist or a reef) only from the next tile, unless it flies.
		/// </summary>
		internal bool Sees(Unit unit)
		{
			if (_viewer.IsFriendOf(unit.Player))
				return true;
			if (unit.Carrier != null || !Sees(unit.Position))
				return false;
			return unit.MovementType == MoveType.Air
				|| !_battlefield.TerrainAt(unit.Position).Hiding
				|| _battlefield.Units.Any(u => _viewer.IsFriendOf(u.Player) && TileDistance.Steps(u.Position, unit.Position) == 1);
		}

		/// <summary>The unit on a tile if the side sees it, otherwise null, as if the tile were empty.</summary>
		internal Unit VisibleUnitAt(Point tile)
		{
			var unit = _battlefield.UnitAt(tile);
			return unit != null && Sees(unit) ? unit : null;
		}

		/// <summary>Marks the tiles within <paramref name="range"/> steps of a tile, counted like attack range.</summary>
		private void SeeAround(Point centre, int range)
		{
			for (var y = centre.Y - range; y <= centre.Y + range; ++y)
				for (var x = centre.X - range; x <= centre.X + range; ++x)
				{
					var tile = new Point(x, y);
					if (_battlefield.Contains(tile) && TileDistance.Steps(centre, tile) <= range)
						_seen[y, x] = true;
				}
		}
	}
}
