using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Units;

namespace TBS.Core.Players
{
	/// <summary>
	/// How the AI's units that can capture choose a building to head for when none is
	/// in reach this turn (#50).
	/// </summary>
	internal static class AICapture
	{
		/// <summary>
		/// Moves a unit that can capture towards the nearest building its player
		/// doesn't own, by path cost, skipping buildings in <paramref name="claimed"/>
		/// and those a unit of its player stands on (it is capturing them). The building
		/// chosen is added to <paramref name="claimed"/>, so each one is wanted by one
		/// unit at most.
		/// </summary>
		/// <returns>The building headed for, or null when there is none it can walk to.</returns>
		internal static Building MoveTowardsABuilding(Unit unit, Terrain[,] terrain, Building[,] buildings, List<Unit> allUnits,
			ISet<Building> claimed)
		{
			var (target, path) = NearestTarget(unit, terrain, buildings, allUnits, claimed);
			if (target == null)
				return null;
			claimed.Add(target);

			// As far along the path as the unit can go this turn and stop.
			var stop = path.LastOrDefault(n => n.DistanceTraveled <= unit.MovingDistance
				&& unit.CanMove(new Vector2(n.Position.X, n.Position.Y), terrain, allUnits));
			if (stop != null)
				unit.Move(new Vector2(stop.Position.X, stop.Position.Y));
			return target;
		}

		/// <summary>
		/// The nearest building to capture by path cost, and the path to it. Buildings
		/// are tried nearest first in tiles; since a step costs at least 1, the search
		/// stops once the next one is further in tiles than the best path found.
		/// </summary>
		private static (Building Target, List<Node> Path) NearestTarget(Unit unit, Terrain[,] terrain, Building[,] buildings,
			List<Unit> allUnits, ISet<Building> claimed)
		{
			var start = new Point((int)unit.Position.X, (int)unit.Position.Y);
			var own = new HashSet<Vector2>(allUnits.Where(u => u.Player == unit.Player && u != unit).Select(u => u.Position));
			var candidates = buildings.Cast<Building>()
				.Where(b => b != null && b.Player != unit.Player && !claimed.Contains(b) && !own.Contains(b.Position)
					&& b.Position != unit.Position)
				.Select(b => (Building: b, Tiles: Math.Abs(b.Position.X - start.X) + Math.Abs(b.Position.Y - start.Y)))
				.OrderBy(c => c.Tiles)
				.ThenBy(c => c.Building.Position.Y)
				.ThenBy(c => c.Building.Position.X);

			var pf = new AStar(terrain, allUnits, unit);
			(Building Target, List<Node> Path) best = (null, null);
			foreach (var (building, tiles) in candidates)
			{
				if (best.Path != null && tiles >= best.Path.Last().DistanceTraveled)
					break;
				var path = pf.FindPath(start, new Point((int)building.Position.X, (int)building.Position.Y));
				if (path != null && path.Any() && (best.Path == null || path.Last().DistanceTraveled < best.Path.Last().DistanceTraveled))
					best = (building, path);
			}
			return best;
		}
	}
}
