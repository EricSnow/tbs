using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Core.Pathfinding
{
	/// <summary>
	/// The cheapest move cost from a unit's tile to every tile within a budget, found
	/// with one Dijkstra flood fill instead of one A* search per tile (#12). The rules
	/// match <see cref="AStar.FindPath"/>: impassable tiles are skipped, a move can pass
	/// through units of its own side (allies included, #127), and it can end on an enemy but not pass through one.
	/// </summary>
	internal sealed class MovementRange
	{
		private static readonly Point[] Directions =
		{
			new Point(0, -1), new Point(0, 1), new Point(-1, 0), new Point(1, 0)
		};

		private readonly Dictionary<Point, int> _costs = new Dictionary<Point, int>();
		private readonly UnitsByTile _units;
		private readonly Player _player;

		/// <param name="map">Terrain, indexed [y, x].</param>
		/// <param name="units">Units on the map; null for none.</param>
		/// <param name="unit">The unit moving, from where it stands.</param>
		/// <param name="maxCost">Tiles that cost more than this to reach are left out.</param>
		internal MovementRange(Terrain[,] map, IEnumerable<Unit> units, Unit unit, int maxCost)
		{
			_units = new UnitsByTile(units);
			_player = unit.Player;
			Start = unit.Position;
			Fill(map, unit, maxCost);
		}

		/// <summary>The tile the unit starts from, which costs 0.</summary>
		internal Point Start { get; }

		/// <summary>The cheapest cost to reach a tile, if it is within the budget.</summary>
		internal bool TryGetCost(Point tile, out int cost)
		{
			return _costs.TryGetValue(tile, out cost);
		}

		/// <summary>Whether the unit can reach a tile within the budget.</summary>
		internal bool CanReach(Point tile)
		{
			return _costs.ContainsKey(tile);
		}

		/// <summary>
		/// Whether the unit can end its move on a tile: its own, or one it can reach with no
		/// other unit on it. A friend that hasn't moved yet is in the way too (#110).
		/// </summary>
		internal bool CanStopOn(Point tile)
		{
			return tile == Start || CanReach(tile) && UnitAt(tile) == null;
		}

		/// <summary>Every tile within the budget, including <see cref="Start"/>, in no particular order.</summary>
		internal IReadOnlyCollection<Point> Tiles => _costs.Keys;

		/// <summary>The unit on a tile, or null if there is none.</summary>
		internal Unit UnitAt(Point tile)
		{
			return _units.At(tile);
		}

		private void Fill(Terrain[,] map, Unit unit, int maxCost)
		{
			var height = map.GetLength(0);
			var width = map.GetLength(1);
			var queue = new PriorityQueue<Point, int>();
			_costs[Start] = 0;
			queue.Enqueue(Start, 0);

			while (queue.TryDequeue(out var tile, out var cost))
			{
				// Skip queue entries made stale by a cheaper route found later.
				if (cost > _costs[tile] || IsEnemy(tile))
					continue;
				foreach (var direction in Directions)
				{
					var next = tile + direction;
					if (next.X < 0 || next.Y < 0 || next.X >= width || next.Y >= height)
						continue;
					var weight = unit.WeightFromType(map[next.Y, next.X]);
					if (weight < 0)
						continue;
					var nextCost = cost + weight;
					if (nextCost > maxCost || _costs.TryGetValue(next, out var known) && known <= nextCost)
						continue;
					_costs[next] = nextCost;
					queue.Enqueue(next, nextCost);
				}
			}
		}

		/// <summary>Whether an enemy unit is on a tile, reachable or not; an ally's (#127) isn't one.</summary>
		internal bool IsEnemy(Point tile)
		{
			var under = _units.At(tile);
			return under != null && !_player.IsFriendOf(under.Player);
		}
	}
}
