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
		/// doesn't own (see <see cref="PlanTowardsABuilding"/>), and claims it.
		/// </summary>
		/// <returns>The building headed for, or null when there is none it can walk to.</returns>
		internal static Building MoveTowardsABuilding(Unit unit, Terrain[,] terrain, Building[,] buildings, List<Unit> allUnits,
			ISet<Building> claimed)
		{
			var plan = PlanTowardsABuilding(unit, terrain, buildings, allUnits, claimed);
			Follow(unit, plan, claimed);
			return plan.Target;
		}

		/// <summary>
		/// Where a unit that can capture would go this turn: towards the nearest building
		/// its player doesn't own, by path cost, skipping buildings in
		/// <paramref name="claimed"/> and those a unit of its player stands on (it is
		/// capturing them). <c>Stop</c> is as far along the path as it can go and stop,
		/// or null when it can't move closer.
		/// </summary>
		/// <returns>The building and where to stop; the building is null when there is none it can walk to.</returns>
		internal static (Building Target, Vector2? Stop) PlanTowardsABuilding(Unit unit, Terrain[,] terrain, Building[,] buildings,
			List<Unit> allUnits, ISet<Building> claimed)
		{
			var (target, path) = NearestTarget(unit, terrain, buildings, allUnits, claimed);
			if (target == null)
				return (null, null);
			var stop = path.LastOrDefault(n => n.DistanceTraveled <= unit.MovingDistance
				&& unit.CanMove(new Vector2(n.Position.X, n.Position.Y), terrain, allUnits));
			return (target, stop == null ? (Vector2?)null : new Vector2(stop.Position.X, stop.Position.Y));
		}

		/// <summary>
		/// Carries out a plan from <see cref="PlanTowardsABuilding"/>: claims the
		/// building, so each one is wanted by one unit at most, and moves.
		/// </summary>
		internal static void Follow(Unit unit, (Building Target, Vector2? Stop) plan, ISet<Building> claimed)
		{
			if (plan.Target == null)
				return;
			claimed.Add(plan.Target);
			if (plan.Stop.HasValue)
				unit.Move(plan.Stop.Value);
		}

		/// <summary>
		/// Whether an enemy unit could likely attack <paramref name="unit"/> on
		/// <paramref name="tile"/> next turn: one that can damage it and is within its
		/// move plus its range (units that move and attack), or within its range where it
		/// stands (units that fire from afar). Terrain costs are left out: a rough guess.
		/// </summary>
		internal static bool Threatened(Unit unit, Vector2 tile, Terrain[,] terrain, Building[,] buildings, IEnumerable<Unit> allUnits) =>
			allUnits.Any(enemy =>
			{
				if (enemy.Player == unit.Player || enemy.Life <= 0 || enemy.Damage(unit, terrain, buildings) <= 0)
					return false;
				var distance = Math.Abs(enemy.Position.X - tile.X) + Math.Abs(enemy.Position.Y - tile.Y);
				return enemy.CanMoveAndAttack()
					? distance <= enemy.MovingDistance + enemy.RangeMax
					: distance >= enemy.RangeMin && distance <= enemy.RangeMax;
			});

		/// <summary>
		/// Which enemies a unit that can capture may attack this turn instead of
		/// heading for a building (#50), or null when it may attack any. Threatened
		/// where it would stop, it fights back; otherwise a Mech still attacks vehicles,
		/// and the others leave every enemy alone.
		/// </summary>
		internal static Func<Unit, bool> Targets(Unit unit, (Building Target, Vector2? Stop) plan, Terrain[,] terrain,
			Building[,] buildings, IEnumerable<Unit> allUnits)
		{
			if (plan.Target == null || Threatened(unit, plan.Stop ?? unit.Position, terrain, buildings, allUnits))
				return null;
			if (unit.Type == "Mech")
				return enemy => enemy.UType == UnitType.Vehicle;
			return enemy => false;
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
