using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Units;

namespace TBS.Core.Session
{
	/// <summary>
	/// The path previewed from a selected unit to the cursor, which the player steers by moving
	/// the cursor, and the tile the unit attacks from along it. <see cref="GameSession"/> makes
	/// one per selection; it shows where the cursor goes and sets no rule.
	/// </summary>
	internal sealed class MovePathPreview
	{
		private readonly Battlefield _battlefield;
		private readonly Unit _unit;
		private readonly int[,] _attacks;
		private Point? _target;

		/// <param name="battlefield">The map the unit is on.</param>
		/// <param name="unit">The selected unit.</param>
		/// <param name="attacks">What the unit can attack, as in <see cref="GameSession.AvailableAttacks"/>.</param>
		internal MovePathPreview(Battlefield battlefield, Unit unit, int[,] attacks)
		{
			_battlefield = battlefield;
			_unit = unit;
			_attacks = attacks;
		}

		/// <summary>The path from the unit to the cursor, or null; see <see cref="GameSession.MovePath"/>.</summary>
		internal List<PathStep> Path { get; private set; }

		/// <summary>
		/// The tile the unit attacks an enemy from: where it is, or, if it can move and attack,
		/// the free tile its path leads to (#110). Without a usable path, it is the cheapest
		/// free tile next to the enemy.
		/// </summary>
		internal Point TileToAttackFrom(Point target)
		{
			if (!_unit.CanMoveAndAttack())
				return _unit.Position;
			return TileBeforeTarget(target) ?? CheapestTileToAttackFrom(target) ?? _unit.Position;
		}

		/// <summary>
		/// The tiles the unit goes through to a tile, its own first: along <see cref="Path"/>,
		/// which the player steered, if that leads there (#148); otherwise the cheapest route.
		/// </summary>
		internal IReadOnlyList<Point> PathFor(Point destination)
		{
			var last = Path?.FindIndex(s => s.Position == destination) ?? -1;
			return last < 0
				? new MoveRoute(_battlefield, _unit).To(destination)
				: Path.Take(last + 1).Select(s => s.Position).Prepend(_unit.Position).ToArray();
		}

		/// <summary>
		/// The last tile of the path before the enemy it ends on, or null if the path doesn't
		/// end there or the unit can't stop on that tile.
		/// </summary>
		private Point? TileBeforeTarget(Point target)
		{
			if (Path == null || !Path.Any() || Path.Last().Position != target)
				return null;
			if (Path.Count == 1)
				return _unit.Position;
			var before = Path[Path.Count - 2];
			return before.DistanceTraveled <= _unit.MoveBudget && _battlefield.UnitAt(before.Position) == null
				? before.Position
				: null;
		}

		/// <summary>
		/// The tile next to an enemy that costs the unit the least to stop on (the first one
		/// row by row if several do), or null if there is none.
		/// </summary>
		private Point? CheapestTileToAttackFrom(Point target)
		{
			var reach = new MovementRange(_battlefield, _unit, _unit.MoveBudget);
			Point? cheapest = null;
			var lowest = int.MaxValue;
			foreach (var step in new[] { new Point(0, -1), new Point(-1, 0), new Point(1, 0), new Point(0, 1) })
			{
				var tile = target + step;
				if (!reach.CanStopOn(tile) || !reach.TryGetCost(tile, out var cost) || cost >= lowest)
					continue;
				cheapest = tile;
				lowest = cost;
			}
			return cheapest;
		}

		/// <summary>
		/// Updates the path to the tile under the cursor, extending the current path where
		/// possible so the player can steer it. Does nothing once the unit has moved, or if
		/// the target hasn't changed.
		/// </summary>
		internal void Update(Point target)
		{
			if (_unit.Moved || target == _target)
				return;
			_target = target;

			var unit = _unit;
			var init = unit.Position;

			// No path goes on past an enemy, so start again from the unit.
			if (Path != null && Path.Any() && Path.Last().Occupied)
				Path = null;

			if (Path != null && Path.Any())
			{
				var pf = new AStar(_battlefield, unit);
				var nodes = pf.FindPath(Path.Last().Position, target, (int)Path.Last().DistanceTraveled);
				while (nodes != null && nodes.Any() && Path.Any()
					&& (nodes.Last().DistanceTraveled > unit.MoveBudget
					|| nodes.Count > 1 && nodes.Last().Occupied && nodes[nodes.Count - 2].Friendly
					|| Path.Count > 0 && nodes.Last().Occupied && Path.Last().Friendly))
				{
					Path.RemoveAt(Path.Count - 1);
					nodes = pf.FindPath(
						Path.Any() ? Path.Last().Position : init,
						target,
						Path.Any() ? (int)Path.Last().DistanceTraveled : 0);
					if (nodes != null && nodes.Count > 1 && nodes.Last().Occupied && nodes[nodes.Count - 2].Friendly)
					{
						var n = pf.FindPath(
							Path.Any() ? Path.Last().Position : init,
							target,
							Path.Any() ? (int)Path.Last().DistanceTraveled : 0,
							new PathRules { ThroughFriends = false });
						if (n != null)
							nodes = n;
					}
				}
				if (Path.Any() && nodes != null)
				{
					var movePathNoNodes = Path.Select(u => u.Position).ToList();
					Path.AddRange(nodes);

					// Remove duplicates
					foreach (var n in nodes)
					{
						if (n.Position == init)
						{
							Path.Clear();
							break;
						}
						var index = movePathNoNodes.IndexOf(n.Position);
						if (index < 0)
							continue;
						Path.RemoveRange(index + 1, Path.Count - index - 1);
						movePathNoNodes.RemoveRange(index + 1, movePathNoNodes.Count - index - 1);
					}
				}
				else
					Path = nodes;
			}
			if (Path == null || !Path.Any())
			{
				var pf = new AStar(_battlefield, unit);
				var nodes = pf.FindPath(init, target);
				if (nodes != null && nodes.Any() &&
					(nodes.Last().DistanceTraveled <= unit.MoveBudget
					|| nodes.Count > 1 && nodes[nodes.Count - 2].DistanceTraveled <= unit.MoveBudget
					&& _attacks[nodes.Last().Position.Y, nodes.Last().Position.X] == 2))
					Path = nodes;
			}

			if (unit.CanMoveAndAttack() && _attacks[target.Y, target.X] == 2 && TileBeforeTarget(target) == null)
				Path = CheapestPathToAttack(target);
		}

		/// <summary>The path to the cheapest tile to attack an enemy from, then onto the enemy's tile.</summary>
		private List<PathStep> CheapestPathToAttack(Point target)
		{
			var unit = _unit;
			var path = new List<PathStep>();
			if (CheapestTileToAttackFrom(target) is Point from && from != unit.Position)
				path = new AStar(_battlefield, unit).FindPath(unit.Position, from);

			// Made by hand, because the enemy may be on terrain this unit can't enter, such as a
			// copter over the sea; a path search leaves that out.
			var cost = (path.LastOrDefault()?.DistanceTraveled ?? 0)
				+ Math.Max(0, unit.WeightFromType(_battlefield.TerrainAt(target)));
			path.Add(new PathStep(target, cost, Occupied: true, Friendly: false));
			return path;
		}
	}
}
