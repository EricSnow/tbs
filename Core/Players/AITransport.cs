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
		/// A carrier of the unit's player that the unit can board and reach this turn,
		/// the nearest first; or null.
		/// </summary>
		/// <param name="unit">The unit to board.</param>
		/// <param name="reach">Where the unit can get to this turn.</param>
		/// <param name="allUnits">The units on the map.</param>
		internal static Unit CarrierInReach(Unit unit, MovementRange reach, List<Unit> allUnits)
		{
			Unit nearest = null;
			var nearestCost = int.MaxValue;
			foreach (var carrier in allUnits)
				if (carrier.Player == unit.Player && unit.CanBoard(carrier) == BoardCheck.Allowed
					&& reach.TryGetCost(carrier.Position, out var cost) && cost < nearestCost)
				{
					nearest = carrier;
					nearestCost = cost;
				}
			return nearest;
		}

		/// <summary>The unit boards a carrier, leaving the map.</summary>
		internal static void Board(Unit unit, Unit carrier, List<Unit> allUnits)
		{
			allUnits.Remove(unit);
			unit.Board(carrier);
		}

		/// <summary>
		/// Plays a loaded carrier's turn: it heads for the building to capture nearest its
		/// first passenger and, once it can stop within <see cref="Unit.DropDistance"/> + 1
		/// tiles of it, drops its passengers there. Otherwise it gets as close as it can
		/// and defends.
		/// </summary>
		internal static void MoveLoaded(Unit carrier, Battlefield battlefield)
		{
			var target = Targets(carrier.Player, battlefield)
				.OrderBy(b => TileDistance.Around(b.Position, carrier.Position))
				.Select(b => (Point?)b.Position)
				.FirstOrDefault();
			var tiles = ReachableTiles(carrier, battlefield);
			var best = target.HasValue
				? tiles.OrderBy(t => TileDistance.Around(t.Tile, target.Value)).ThenBy(t => t.Cost).First().Tile
				: carrier.Position;

			if (!target.HasValue || TileDistance.Around(best, target.Value) <= Unit.DropDistance + 1)
			{
				var plan = carrier.PlanDrop(best, battlefield);
				if (plan.Count > 0)
				{
					carrier.MoveTo(best, battlefield);
					foreach (var (unit, tile) in plan)
					{
						unit.DropAt(tile);
						battlefield.Units.Add(unit);
					}
					return;
				}
			}
			carrier.MoveTo(best, battlefield);
			carrier.Defend();
		}

		/// <summary>
		/// For an empty carrier: the tile it can reach that is nearest a unit of its
		/// player waiting for a lift it could carry, or null when nobody is waiting.
		/// </summary>
		internal static Point? PickUpTile(Unit carrier, Battlefield battlefield)
		{
			if (carrier.Definition.CarryCapacity == 0 || carrier.Cargo.Count > 0)
				return null;
			var waiting = battlefield.Units
				.Where(u => u.Player == carrier.Player && u != carrier
					&& carrier.Definition.CanCarryType(u.Type)
					&& u.Definition.CarrySize <= carrier.Definition.CarryCapacity
					&& NeedsLift(u, battlefield))
				.OrderBy(u => TileDistance.Around(u.Position, carrier.Position))
				.FirstOrDefault();
			if (waiting == null)
				return null;
			return ReachableTiles(carrier, battlefield)
				.OrderBy(t => TileDistance.Around(t.Tile, waiting.Position))
				.ThenBy(t => t.Cost)
				.First().Tile;
		}

		/// <summary>
		/// Buys one carrier when units of the player want a lift and no carrier of theirs
		/// can take them: the cheapest one a free production building makes that can
		/// carry one of them and that the player can afford. Returns it, or null.
		/// </summary>
		internal static Unit BuyCarrier(Player ai, Battlefield battlefield, UnitCatalog catalog)
		{
			var waiting = battlefield.Units
				.Where(u => u.Player == ai && NeedsLift(u, battlefield))
				.ToList();
			if (waiting.Count == 0)
				return null;
			var carriers = battlefield.Units.Where(c => c.Player == ai && c.Definition.CarryCapacity > 0).ToList();
			if (waiting.Any(u => carriers.Any(c => u.CanBoard(c) == BoardCheck.Allowed)))
				return null;

			var choice = AIPurchasing.FreeProductionBuildings(ai, battlefield, catalog)
				.SelectMany(b => catalog.GetPrices(b.Type).Select(p => (Building: b, Type: p.Key, Price: p.Value)))
				.Where(o => o.Price <= ai.Money)
				.Where(o =>
				{
					var definition = catalog.Definition(o.Type);
					return waiting.Any(u => definition.CanCarryType(u.Type) && u.Definition.CarrySize <= definition.CarryCapacity);
				})
				.OrderBy(o => o.Price)
				.ThenBy(o => o.Type, StringComparer.Ordinal)
				.FirstOrDefault();
			if (choice.Type == null)
				return null;

			var bought = catalog.Create(choice.Type, ai, choice.Building.Position, true);
			bought.Moved = true;
			battlefield.Units.Add(bought);
			return bought;
		}

		/// <summary>
		/// Whether a carrier of a type can take a unit that wants a lift to where it can walk
		/// to a building to capture within <see cref="TurnsBeforeALift"/> turns (#165): from
		/// where it starts, the carrier can get to a tile the unit can walk to, to board it,
		/// and to a tile from which the unit can be dropped, within <see cref="Unit.DropDistance"/>,
		/// onto such a place. False for a unit that can already walk to a building. Other
		/// units are left out, because they move.
		/// </summary>
		/// <param name="carrier">The carrier's type; it must be one that can carry the unit.</param>
		/// <param name="from">Where the carrier is, or the building that would make it.</param>
		/// <param name="passenger">The unit that wants a lift, on the map.</param>
		/// <param name="battlefield">The map.</param>
		internal static bool CanDeliver(UnitDefinition carrier, Point from, Unit passenger, Battlefield battlefield)
		{
			var toTargets = TerrainReach.Towards(battlefield, passenger.Definition,
				Targets(passenger.Player, battlefield).Select(b => b.Position));
			bool WalksToATarget(Point tile) =>
				toTargets.TryGetValue(tile, out var cost) && cost <= TurnsBeforeALift * passenger.MovingDistance;
			if (WalksToATarget(passenger.Position))
				return false;

			var carrierTiles = TerrainReach.From(battlefield, carrier, from).Keys;
			var passengerTiles = TerrainReach.From(battlefield, passenger.Definition, passenger.Position);
			return carrierTiles.Any(passengerTiles.ContainsKey)
				&& carrierTiles.Any(t => Unit.TilesInDropReach(t, battlefield).Any(WalksToATarget));
		}

		/// <summary>Buildings a player can capture.</summary>
		private static IEnumerable<Building> Targets(Player player, Battlefield battlefield) =>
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
