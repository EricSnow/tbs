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

		/// <param name="battlefield">The map as the player sees it (#185): a hidden enemy is no obstacle to the preview.</param>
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
		/// The route the player means the unit to take to a tile, its own tile first: along
		/// <see cref="Path"/>, which they steered, if that leads there (#148); otherwise the
		/// cheapest route they see.
		/// </summary>
		internal IReadOnlyList<Point> PlannedRoute(Point destination)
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

			// No path goes on past an enemy, so start again from the unit.
			if (Path != null && Path.Any() && Path.Last().Occupied)
				Path = null;

			if (Path != null && Path.Any())
				Extend(target);
			if (Path == null || !Path.Any())
				StartAgain(target);

			if (_unit.CanMoveAndAttack() && _attacks[target.Y, target.X] == 2 && TileBeforeTarget(target) == null)
				Path = CheapestPathToAttack(target);
		}

		/// <summary>
		/// Goes on from the end of the path to the target, as the player steers it: drops tiles
		/// from its end until the rest is affordable, then cuts any loop the new stretch makes.
		/// </summary>
		private void Extend(Point target)
		{
			var search = new AStar(_battlefield, _unit);
			var stretch = search.FindPath(Path.Last().Position, target, (int)Path.Last().DistanceTraveled);
			while (stretch != null && stretch.Any() && Path.Any() && MustShorten(stretch))
			{
				Path.RemoveAt(Path.Count - 1);
				stretch = SearchFromEnd(search, target);
			}
			if (Path.Any() && stretch != null)
				AppendCuttingLoops(stretch);
			else
				Path = stretch;
		}

		/// <summary>
		/// Whether the path must lose its last tile before a stretch can follow it: the stretch
		/// costs more than the unit can move, or it ends on an enemy while the tile before that
		/// enemy, or the path's own last tile, holds a friend.
		/// </summary>
		private bool MustShorten(List<PathStep> stretch) =>
			stretch.Last().DistanceTraveled > _unit.MoveBudget
			|| EndsOnEnemyPastFriend(stretch)
			|| stretch.Last().Occupied && Path.Last().Friendly;

		/// <summary>
		/// The stretch from the end of the path (or the unit, once the path is empty) to the
		/// target, going round friends when it would otherwise reach an enemy from one's tile.
		/// </summary>
		private List<PathStep> SearchFromEnd(AStar search, Point target)
		{
			var from = Path.Any() ? Path.Last().Position : _unit.Position;
			var spent = Path.Any() ? (int)Path.Last().DistanceTraveled : 0;
			var stretch = search.FindPath(from, target, spent);
			if (EndsOnEnemyPastFriend(stretch))
				stretch = search.FindPath(from, target, spent, new PathRules { ThroughFriends = false }) ?? stretch;
			return stretch;
		}

		private static bool EndsOnEnemyPastFriend(List<PathStep> stretch) =>
			stretch != null && stretch.Count > 1 && stretch.Last().Occupied && stretch[stretch.Count - 2].Friendly;

		/// <summary>
		/// Adds a stretch to the path, cutting it back to any tile the stretch goes through
		/// again, and to nothing if it comes back to the unit.
		/// </summary>
		private void AppendCuttingLoops(List<PathStep> stretch)
		{
			var earlier = Path.Select(u => u.Position).ToList();
			Path.AddRange(stretch);
			foreach (var step in stretch)
			{
				if (step.Position == _unit.Position)
				{
					Path.Clear();
					return;
				}
				var index = earlier.IndexOf(step.Position);
				if (index < 0)
					continue;
				Path.RemoveRange(index + 1, Path.Count - index - 1);
				earlier.RemoveRange(index + 1, earlier.Count - index - 1);
			}
		}

		/// <summary>
		/// Starts the path again from the unit: the cheapest path to the target, kept if the unit
		/// can move there, or can attack the enemy there from the tile before it.
		/// </summary>
		private void StartAgain(Point target)
		{
			var path = new AStar(_battlefield, _unit).FindPath(_unit.Position, target);
			if (path != null && path.Any()
				&& (path.Last().DistanceTraveled <= _unit.MoveBudget || IsAttackFromTheTileBefore(path)))
				Path = path;
		}

		private bool IsAttackFromTheTileBefore(List<PathStep> path) =>
			path.Count > 1 && path[path.Count - 2].DistanceTraveled <= _unit.MoveBudget
			&& _attacks[path.Last().Position.Y, path.Last().Position.X] == 2;

		/// <summary>The path to the cheapest tile to attack an enemy from, then onto the enemy's tile.</summary>
		private List<PathStep> CheapestPathToAttack(Point target)
		{
			var path = new List<PathStep>();
			if (CheapestTileToAttackFrom(target) is Point from && from != _unit.Position)
				path = new AStar(_battlefield, _unit).FindPath(_unit.Position, from);

			// Made by hand, because the enemy may be on terrain this unit can't enter, such as a
			// copter over the sea; a path search leaves that out.
			var cost = (path.LastOrDefault()?.DistanceTraveled ?? 0)
				+ Math.Max(0, _unit.WeightFromType(_battlefield.TerrainAt(target)));
			path.Add(new PathStep(target, cost, Occupied: true, Friendly: false));
			return path;
		}
	}
}
