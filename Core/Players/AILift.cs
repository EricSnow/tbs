using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Units;

namespace TBS.Core.Players
{
	/// <summary>
	/// Where a unit can board a carrier and be dropped to get to a building to capture
	/// (#165). It goes by terrain alone: other units are left out, because they move
	/// before a lift, which takes several turns, is over.
	/// </summary>
	internal sealed class AILift
	{
		private readonly Unit _passenger;
		private readonly Battlefield _battlefield;
		/// <summary>What the passenger's walk to the nearest building to capture costs, from each tile it can walk there from.</summary>
		private readonly Dictionary<Point, int> _walkToTarget;
		private Dictionary<Point, int> _walk;

		/// <param name="passenger">The unit to take, on the map or already aboard.</param>
		/// <param name="battlefield">The map.</param>
		internal AILift(Unit passenger, Battlefield battlefield)
		{
			_passenger = passenger;
			_battlefield = battlefield;
			_walkToTarget = TerrainReach.Towards(battlefield, passenger.Definition,
				AITransport.Targets(passenger.Player, battlefield).Select(b => b.Position));
		}

		/// <summary>What walking to each tile costs the passenger, from where it stands.</summary>
		private Dictionary<Point, int> Walk => _walk ??= TerrainReach.From(_battlefield, _passenger.Definition, _passenger.Position);

		/// <summary>
		/// Whether the passenger is close enough to a building to capture on a tile: within
		/// <see cref="AITransport.TurnsBeforeALift"/> turns' walk, so it wouldn't want a lift there.
		/// </summary>
		/// <param name="tile">The tile.</param>
		/// <param name="cost">What that walk costs.</param>
		internal bool IsCloseEnough(Point tile, out int cost) =>
			_walkToTarget.TryGetValue(tile, out cost) && cost <= AITransport.TurnsBeforeALift * _passenger.MovingDistance;

		/// <summary>Whether the passenger can't walk to any building to capture from where it is, however long it took.</summary>
		internal bool IsOnlyWayThere => !_walkToTarget.ContainsKey(_passenger.Position);

		/// <summary>
		/// Whether a carrier can take the passenger to where it is close enough to a building:
		/// it can get to a tile where the passenger can board it, and to one of
		/// <see cref="DropTiles"/>. It doesn't say whether the passenger wants one: enemies may
		/// block a short walk (<see cref="AITransport.NeedsLift"/>), and a carrier fly over them.
		/// </summary>
		/// <param name="carrier">The carrier's type; it must be one that can carry the passenger.</param>
		/// <param name="from">Where the carrier is, or the building that would make it.</param>
		internal bool CanBeMadeBy(UnitDefinition carrier, Point from) =>
			BoardingTiles(carrier, from).Count > 0
			&& DropTiles(carrier, from).Any();

		/// <summary>
		/// The tiles a carrier can get to from which it would drop the passenger close enough
		/// to a building. A drop always lands on the nearest tile the unit can stand on
		/// (<see cref="Unit.PlanDrop"/>), so half way across a strait isn't one of them when
		/// the near shore is no further than the other.
		/// </summary>
		internal IEnumerable<Point> DropTiles(UnitDefinition carrier, Point from) =>
			TerrainReach.From(_battlefield, carrier, from).Keys.Where(tile =>
				Unit.TilesInDropReach(tile, _battlefield)
					.Where(t => _passenger.Definition.CanStandOn(_battlefield.TerrainAt(t)))
					.Take(1)
					.Any(t => IsCloseEnough(t, out _)));

		/// <summary>
		/// Where a carrier should wait for the passenger, the shortest walk first: the tiles
		/// both can get to that the passenger can walk to in one turn, or the nearest one when
		/// all are further. The passenger's own tile is there only when it is the only one: it
		/// has to step off it, because it boards by walking onto the carrier's tile.
		/// </summary>
		internal IReadOnlyList<Point> BoardingTiles(UnitDefinition carrier, Point from)
		{
			if (Walk.Count == 1)
				return [];
			var shared = TerrainReach.From(_battlefield, carrier, from).Keys
				.Where(Walk.ContainsKey)
				.OrderBy(t => t == _passenger.Position)
				.ThenBy(t => Walk[t])
				.ThenBy(t => t.Y)
				.ThenBy(t => t.X)
				.ToList();
			var near = shared.Where(t => t != _passenger.Position && Walk[t] <= _passenger.MoveBudget).ToList();
			return near.Count > 0 ? near : shared.Take(1).ToList();
		}

		/// <summary>What walking to a tile costs the passenger, or the highest number when it can't.</summary>
		internal int WalkTo(Point tile) => Walk.TryGetValue(tile, out var cost) ? cost : int.MaxValue;
	}
}
