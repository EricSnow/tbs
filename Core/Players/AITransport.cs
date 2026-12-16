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
		internal static bool NeedsLift(Unit unit, Terrain[,] terrain, Building[,] buildings, List<Unit> allUnits)
		{
			if (!unit.CanCapture || unit.Carrier != null)
				return false;
			var targets = Targets(unit.Player, buildings).ToList();
			if (targets.Count == 0 || targets.Any(t => t.Position == unit.Position))
				return false;
			var walk = new MovementRange(terrain, allUnits, unit, TurnsBeforeALift * unit.MovingDistance);
			return !targets.Any(t => walk.CanReach(Tile(t.Position)));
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
					&& reach.TryGetCost(Tile(carrier.Position), out var cost) && cost < nearestCost)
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
		internal static void MoveLoaded(Unit carrier, Terrain[,] terrain, Building[,] buildings, List<Unit> allUnits)
		{
			var target = Targets(carrier.Player, buildings)
				.OrderBy(b => Distance(b.Position, carrier.Position))
				.Select(b => (Vector2?)b.Position)
				.FirstOrDefault();
			var tiles = ReachableTiles(carrier, terrain, allUnits);
			var best = target.HasValue
				? tiles.OrderBy(t => Distance(t.Tile, target.Value)).ThenBy(t => t.Cost).First().Tile
				: carrier.Position;

			if (!target.HasValue || Distance(best, target.Value) <= Unit.DropDistance + 1)
			{
				var plan = carrier.PlanDrop(best, terrain, allUnits);
				if (plan.Count > 0)
				{
					carrier.Move(best);
					foreach (var (unit, tile) in plan)
					{
						unit.DropAt(tile);
						allUnits.Add(unit);
					}
					return;
				}
			}
			carrier.Move(best);
			carrier.Defend();
		}

		/// <summary>
		/// For an empty carrier: the tile it can reach that is nearest a unit of its
		/// player waiting for a lift it could carry, or null when nobody is waiting.
		/// </summary>
		internal static Vector2? PickUpTile(Unit carrier, Terrain[,] terrain, Building[,] buildings, List<Unit> allUnits)
		{
			if (carrier.Definition.CarryCapacity == 0 || carrier.Cargo.Count > 0)
				return null;
			var waiting = allUnits
				.Where(u => u.Player == carrier.Player && u != carrier
					&& carrier.Definition.CanCarryType(u.Type)
					&& u.Definition.CarrySize <= carrier.Definition.CarryCapacity
					&& NeedsLift(u, terrain, buildings, allUnits))
				.OrderBy(u => Distance(u.Position, carrier.Position))
				.FirstOrDefault();
			if (waiting == null)
				return null;
			return ReachableTiles(carrier, terrain, allUnits)
				.OrderBy(t => Distance(t.Tile, waiting.Position))
				.ThenBy(t => t.Cost)
				.First().Tile;
		}

		/// <summary>
		/// Buys one carrier when units of the player want a lift and no carrier of theirs
		/// can take them: the cheapest one a free production building makes that can
		/// carry one of them and that the player can afford. Returns it, or null.
		/// </summary>
		internal static Unit BuyCarrier(Player ai, Terrain[,] terrain, Building[,] buildings, List<Unit> allUnits, UnitCatalog catalog)
		{
			var waiting = allUnits
				.Where(u => u.Player == ai && NeedsLift(u, terrain, buildings, allUnits))
				.ToList();
			if (waiting.Count == 0)
				return null;
			var carriers = allUnits.Where(c => c.Player == ai && c.Definition.CarryCapacity > 0).ToList();
			if (waiting.Any(u => carriers.Any(c => u.CanBoard(c) == BoardCheck.Allowed)))
				return null;

			var choice = AIPurchasing.FreeProductionBuildings(ai, buildings, allUnits, catalog)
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
			allUnits.Add(bought);
			return bought;
		}

		/// <summary>Buildings a player doesn't own yet.</summary>
		private static IEnumerable<Building> Targets(Player player, Building[,] buildings)
		{
			for (var y = 0; y < buildings.GetLength(0); ++y)
				for (var x = 0; x < buildings.GetLength(1); ++x)
					if (buildings[y, x] != null && buildings[y, x].Player != player)
						yield return buildings[y, x];
		}

		/// <summary>Tiles a unit can stop on this turn, with their cost, including its own tile.</summary>
		private static List<(Vector2 Tile, float Cost)> ReachableTiles(Unit unit, Terrain[,] terrain, List<Unit> allUnits)
		{
			var tiles = new List<(Vector2, float)> { (unit.Position, 0) };
			var reach = new MovementRange(terrain, allUnits, unit, unit.MovingDistance);
			var start = reach.Start;

			// Row by row, so ties between tiles go to the one the AI has always picked.
			for (var y = Math.Max(start.Y - unit.MovingDistance, 0); y <= Math.Min(start.Y + unit.MovingDistance, terrain.GetLength(0) - 1); ++y)
				for (var x = Math.Max(start.X - unit.MovingDistance, 0); x <= Math.Min(start.X + unit.MovingDistance, terrain.GetLength(1) - 1); ++x)
				{
					var tile = new Point(x, y);
					if (tile != start && reach.UnitAt(tile) == null && reach.TryGetCost(tile, out var cost))
						tiles.Add((new Vector2(x, y), cost));
				}
			return tiles;
		}

		/// <summary>Distance in tiles, a diagonal step counting as one, as for dropping.</summary>
		internal static float Distance(Vector2 a, Vector2 b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

		private static Point Tile(Vector2 position) => new Point((int)position.X, (int)position.Y);
	}
}
