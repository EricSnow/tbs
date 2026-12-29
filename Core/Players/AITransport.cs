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
	/// How the AI uses transports (#47): units that capture but are far from anything
	/// to capture board a carrier, which takes them close to a building and drops them.
	/// </summary>
	internal static class AITransport
	{
		/// <summary>How many turns' walk away a building can be before a unit wants a lift.</summary>
		internal const int TurnsBeforeALift = 2;

		/// <summary>
		/// Whether a unit on the map wants a lift: it can capture, isn't capturing, and
		/// no building it could capture is within <see cref="TurnsBeforeALift"/> turns' walk
		/// (or it can't walk to any, for example across water). False when there is
		/// nothing left to capture.
		/// </summary>
		internal static bool NeedsLift(Unit unit, Battlefield battlefield)
		{
			if (!unit.CanCapture || unit.Carrier != null)
				return false;
			var targets = Targets(unit.Player, battlefield).ToList();
			if (targets.Count == 0 || targets.Any(t => t.Position == unit.Position))
				return false;
			var walk = new MovementRange(battlefield, unit, TurnsBeforeALift * unit.MovingDistance);
			return !targets.Any(t => walk.CanReach(t.Position));
		}

		/// <summary>
		/// A carrier of the unit's player that the unit can board and reach this turn, and
		/// that can take it to something to capture (#165), the nearest first; or null.
		/// </summary>
		/// <param name="unit">The unit to board.</param>
		/// <param name="reach">Where the unit can get to this turn.</param>
		/// <param name="battlefield">The map the unit is on.</param>
		internal static Unit CarrierInReach(Unit unit, MovementRange reach, Battlefield battlefield)
		{
			var lift = new AILift(unit, battlefield);
			return CarriersFor(unit, battlefield)
				.Where(c => reach.CanReach(c.Position))
				.OrderBy(c => reach.TryGetCost(c.Position, out var cost) ? cost : int.MaxValue)
				.FirstOrDefault(c => lift.CanBeMadeBy(c.Definition, c.Position));
		}

		/// <summary>
		/// Where a unit that can't walk to anything to capture should go to be picked up (#165):
		/// the tile nearest it that a carrier of its player can get to, for the nearest one with
		/// room that can take it to something to capture. Its own tile when that is the only one;
		/// null without such a carrier, or when it can walk, since the carrier comes to it then.
		/// </summary>
		internal static Point? MeetingTile(Unit unit, Battlefield battlefield)
		{
			var lift = new AILift(unit, battlefield);
			if (!lift.IsOnlyWayThere)
				return null;
			var carrier = CarriersFor(unit, battlefield)
				.OrderBy(c => TileDistance.Around(c.Position, unit.Position))
				.FirstOrDefault(c => lift.CanBeMadeBy(c.Definition, c.Position));
			return carrier == null ? null : lift.BoardingTiles(carrier.Definition, carrier.Position)[0];
		}

		/// <summary>The carriers of a unit's player with room for it.</summary>
		private static IEnumerable<Unit> CarriersFor(Unit unit, Battlefield battlefield) =>
			battlefield.Units.Where(c => unit.CanBoard(c) == BoardCheck.Allowed);

		/// <summary>The unit boards a carrier, leaving the map.</summary>
		internal static void Board(Unit unit, Unit carrier, List<Unit> allUnits)
		{
			allUnits.Remove(unit);
			unit.Board(carrier);
		}

		/// <summary>
		/// Plays a loaded carrier's turn: it heads for the nearest place, by what its own move
		/// costs, to drop its first passenger close enough to a building to capture
		/// (<see cref="AILift"/>), and drops its passengers once it gets to one. When it can't
		/// get to any, it lets them off at the first place it can, rather than carry them around
		/// (#165). Otherwise it gets as close as it can and defends.
		/// </summary>
		internal static void MoveLoaded(Unit carrier, Battlefield battlefield)
		{
			var passenger = carrier.Cargo[0];
			var lift = new AILift(passenger, battlefield);
			var tiles = ReachableTiles(carrier, battlefield);
			var drops = tiles
				.Select(t => (t.Tile, t.Cost, Plan: carrier.PlanDrop(t.Tile, battlefield)))
				.Where(d => d.Plan.Count > 0 && d.Plan[0].Unit == passenger)
				.Select(d => (d.Tile, d.Cost, d.Plan, IsCloseEnough: lift.IsCloseEnough(d.Plan[0].Tile, out var walk), Walk: walk))
				.ToList();

			var goals = lift.DropTiles(carrier.Definition, carrier.Position).ToList();
			var drop = drops.Where(d => d.IsCloseEnough).OrderBy(d => d.Walk).ThenBy(d => d.Cost).FirstOrDefault();
			if (drop.Plan == null && goals.Count == 0)
				drop = drops.OrderBy(d => d.Cost).FirstOrDefault();
			if (drop.Plan != null)
			{
				carrier.MoveTo(drop.Tile, battlefield);
				foreach (var (unit, tile) in drop.Plan)
				{
					unit.DropAt(tile);
					battlefield.Units.Add(unit);
				}
				return;
			}

			var toGoal = TerrainReach.Towards(battlefield, carrier.Definition, goals);
			carrier.MoveTo(tiles.OrderBy(t => CostOf(toGoal, t.Tile)).ThenBy(t => t.Cost).First().Tile, battlefield);
			carrier.Defend();
		}

		/// <summary>
		/// For an empty carrier: where to go this turn to fetch the nearest unit of its player
		/// that wants a lift and that it can take to something to capture (#165), or null when
		/// there is none. That is on a tile where the unit can board it, or on the way there.
		/// </summary>
		internal static Point? PickUpTile(Unit carrier, Battlefield battlefield)
		{
			if (carrier.Definition.CarryCapacity == 0 || carrier.Cargo.Count > 0)
				return null;
			var lift = battlefield.Units
				.Where(u => u.CanBoard(carrier) == BoardCheck.Allowed && NeedsLift(u, battlefield))
				.OrderBy(u => TileDistance.Around(u.Position, carrier.Position))
				.Select(u => new AILift(u, battlefield))
				.FirstOrDefault(l => l.CanBeMadeBy(carrier.Definition, carrier.Position));
			if (lift == null)
				return null;
			var toBoarding = TerrainReach.Towards(battlefield, carrier.Definition,
				lift.BoardingTiles(carrier.Definition, carrier.Position));
			return ReachableTiles(carrier, battlefield)
				.OrderBy(t => CostOf(toBoarding, t.Tile))
				.ThenBy(t => lift.WalkTo(t.Tile))
				.ThenBy(t => t.Cost)
				.First().Tile;
		}

		/// <summary>A tile's cost, or the highest number for a tile without one, to sort it last.</summary>
		private static int CostOf(Dictionary<Point, int> costs, Point tile) =>
			costs.TryGetValue(tile, out var cost) ? cost : int.MaxValue;

		/// <summary>
		/// Buys one carrier when units of the player want a lift and no carrier of theirs
		/// can take them: the cheapest one a free production building makes that can take one
		/// of them to something to capture (#165) and that the player can afford, even when a
		/// cheaper one could carry it but not get there. Returns it, or null.
		/// </summary>
		internal static Unit BuyCarrier(Player ai, Battlefield battlefield, UnitCatalog catalog)
		{
			var waiting = battlefield.Units
				.Where(u => u.Player == ai && NeedsLift(u, battlefield))
				.Select(u => (Unit: u, Lift: new AILift(u, battlefield)))
				.Where(w => !CarriersFor(w.Unit, battlefield).Any(c => w.Lift.CanBeMadeBy(c.Definition, c.Position)))
				.ToList();
			if (waiting.Count == 0)
				return null;

			var choice = AIPurchasing.FreeProductionBuildings(ai, battlefield, catalog)
				.SelectMany(b => catalog.GetPrices(b.Type).Select(p => (Building: b, Type: p.Key, Price: p.Value)))
				.Where(o => o.Price <= ai.Money)
				.OrderBy(o => o.Price)
				.ThenBy(o => o.Type, StringComparer.Ordinal)
				.FirstOrDefault(o =>
				{
					var definition = catalog.Definition(o.Type);
					return waiting.Any(w => definition.CanCarryType(w.Unit.Type)
						&& w.Unit.Definition.CarrySize <= definition.CarryCapacity
						&& w.Lift.CanBeMadeBy(definition, o.Building.Position));
				});
			if (choice.Type == null)
				return null;

			var bought = catalog.Create(choice.Type, ai, choice.Building.Position, true);
			bought.Moved = true;
			battlefield.Units.Add(bought);
			return bought;
		}

		/// <summary>Buildings a player can capture.</summary>
		internal static IEnumerable<Building> Targets(Player player, Battlefield battlefield) =>
			battlefield.AllBuildings.Where(b => b.CanBeCapturedBy(player));

		/// <summary>Tiles a unit can stop on this turn, with their cost, including its own tile.</summary>
		private static List<(Point Tile, float Cost)> ReachableTiles(Unit unit, Battlefield battlefield)
		{
			var tiles = new List<(Point, float)> { (unit.Position, 0) };
			var reach = new MovementRange(battlefield, unit, unit.MoveBudget);
			var start = reach.Start;

			// Row by row, so ties between tiles go to the one the AI has always picked.
			for (var y = Math.Max(start.Y - unit.MoveBudget, 0); y <= Math.Min(start.Y + unit.MoveBudget, battlefield.Height - 1); ++y)
				for (var x = Math.Max(start.X - unit.MoveBudget, 0); x <= Math.Min(start.X + unit.MoveBudget, battlefield.Width - 1); ++x)
				{
					var tile = new Point(x, y);
					if (tile != start && reach.UnitAt(tile) == null && reach.TryGetCost(tile, out var cost))
						tiles.Add((tile, cost));
				}
			return tiles;
		}
	}
}
