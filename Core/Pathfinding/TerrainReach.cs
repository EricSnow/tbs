using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Core.Pathfinding
{
	/// <summary>
	/// The cheapest move costs over the whole map for a unit type, by terrain alone
	/// (#165). Units are left out, because they move before a plan that takes more than
	/// one turn is carried out; this is for such plans, like where a transport can go.
	/// <see cref="MovementRange"/> is the one for this turn's moves.
	/// </summary>
	internal static class TerrainReach
	{
		private static readonly Point[] Directions =
		{
			new Point(0, -1), new Point(0, 1), new Point(-1, 0), new Point(1, 0)
		};

		/// <summary>The cheapest cost from a tile to every tile the unit type can get to; the tile itself costs 0.</summary>
		internal static Dictionary<Point, int> From(Battlefield battlefield, UnitDefinition unit, Point start) =>
			Fill(battlefield, unit, new[] { (start, 0) });

		/// <summary>
		/// The cheapest cost to the nearest of some tiles from every tile the unit type can
		/// stand on and get there from; the tiles themselves cost 0. Like a move, it pays for
		/// every tile entered, the last one included. Tiles the unit type can't enter are left out.
		/// </summary>
		internal static Dictionary<Point, int> Towards(Battlefield battlefield, UnitDefinition unit, IEnumerable<Point> ends)
		{
			// Filling outwards from the ends, each tile pays its own weight instead of the
			// weight of the tile it leads to; taking that off again gives the move's cost.
			var seeds = ends
				.Select(e => (Tile: e, Cost: unit.WeightOn(battlefield.TerrainAt(e))))
				.Where(s => s.Cost >= 0);
			return Fill(battlefield, unit, seeds)
				.ToDictionary(c => c.Key, c => c.Value - unit.WeightOn(battlefield.TerrainAt(c.Key)));
		}

		/// <summary>
		/// A Dijkstra flood fill from tiles with a starting cost each, adding the weight of
		/// every tile entered. A tile's first cost is its cheapest, since entering it costs
		/// the same from every side, so no entry in the queue goes stale.
		/// </summary>
		private static Dictionary<Point, int> Fill(Battlefield battlefield, UnitDefinition unit, IEnumerable<(Point Tile, int Cost)> seeds)
		{
			var costs = new Dictionary<Point, int>();
			var queue = new PriorityQueue<Point, int>();
			foreach (var (tile, cost) in seeds)
			{
				costs[tile] = cost;
				queue.Enqueue(tile, cost);
			}

			while (queue.TryDequeue(out var tile, out var cost))
				foreach (var direction in Directions)
				{
					var next = tile + direction;
					if (!battlefield.Contains(next))
						continue;
					var weight = unit.WeightOn(battlefield.TerrainAt(next));
					if (weight < 0 || costs.TryGetValue(next, out var known) && known <= cost + weight)
						continue;
					costs[next] = cost + weight;
					queue.Enqueue(next, cost + weight);
				}
			return costs;
		}
	}
}
