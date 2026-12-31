using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Core.Players
{
	/// <summary>
	/// Lets an AI player buy units (issue #23): turns the game state into
	/// <see cref="PurchaseRequest"/>s for the <c>TBS.AI</c> purchase decision and
	/// carries out its answers with a <see cref="PurchaseHandler"/>.
	/// </summary>
	internal static class AIPurchasing
	{
		/// <summary>
		/// Buys units for an AI: asks the purchase decision what to buy next, makes
		/// it at the first free building of the type it names, and asks again until
		/// it says to buy nothing (#97). Each purchase fills a building, so this ends.
		/// Call after the AI has moved its units, so bought units wait until next
		/// turn and units no longer block the buildings they stood on.
		/// </summary>
		/// <returns>The units bought.</returns>
		public static List<Unit> BuyUnits(PlayerAI ai, Battlefield battlefield, DecisionFactory decisions, UnitCatalog catalog)
		{
			var decision = decisions.Create<PurchaseRequest, PurchaseResponse>(PurchaseDecision.DecisionName);
			var options = Options(catalog);
			var bought = new List<Unit>();
			while (true)
			{
				var free = FreeProductionBuildings(ai, battlefield, catalog).ToList();
				var request = RequestFor(ai, free, battlefield, options,
					UnitCounts.Of(bought.Select(u => CategoryOf(u.MovementType))));
				var response = decision.Decide(request);
				var building = response.Unit == null ? null : free.FirstOrDefault(b => b.Type.ToString() == response.Unit.Building);
				if (building == null)
					return bought;
				var handler = new PurchaseHandler(ai, building, battlefield, catalog);
				if (!handler.Handle(response))
					return bought;
				bought.Add(handler.Bought);
				ai.RecordPurchase(handler.Bought);
			}
		}

		/// <summary>The category of a unit, from how it moves.</summary>
		public static UnitCategory CategoryOf(MoveType movement)
		{
			switch (movement)
			{
				case MoveType.Air:
					return UnitCategory.Air;
				case MoveType.Ship:
				case MoveType.Transport:
					return UnitCategory.Sea;
				default:
					return UnitCategory.Land;
			}
		}

		/// <summary>
		/// Every unit a building can make, from the unit data, with the stats used to
		/// choose between units of the same price.
		/// </summary>
		public static IReadOnlyList<UnitOption> Options(UnitCatalog catalog)
		{
			var probe = new Player(0, 1);
			return GameData.BuildingTypes
				.SelectMany(building => catalog.GetPrices(building).Select(price =>
				{
					var unit = catalog.Create(price.Key, probe, Point.Zero);
					return new UnitOption(price.Key, CategoryOf(unit.MovementType), price.Value, building.ToString())
					{
						Attack = AttackValue(price.Key, catalog),
						Toughness = Toughness(price.Key, catalog),
						Movement = unit.MovingDistance,
						CanCapture = unit.CanCapture,
					};
				}))
				.ToList();
		}

		/// <summary>
		/// How hard a unit type hits: the average base damage of its best weapon
		/// against every unit type, counting 0 for those it can't hurt. Units have no
		/// single attack value, so it comes from the damage chart.
		/// </summary>
		public static double AttackValue(string type, UnitCatalog catalog)
		{
			var all = catalog.Types.ToList();
			return all.Count == 0 ? 0 : all.Average(defender => catalog.BaseDamage(type, defender));
		}

		/// <summary>
		/// How many hits a unit type can take: full health (100) divided by the
		/// average base damage it takes from the unit types that can hurt it.
		/// Units nothing can hurt get <see cref="double.MaxValue"/>; units any attack
		/// destroys (the Cruise Missile) take one.
		/// </summary>
		public static double Toughness(string type, UnitCatalog catalog)
		{
			if (catalog.Definition(type)?.DestroyedWhenAttacked == true)
				return 1;
			var damages = catalog.Types.Select(attacker => catalog.BaseDamage(attacker, type)).Where(d => d > 0).ToList();
			return damages.Count == 0 ? double.MaxValue : 100.0 / damages.Average();
		}

		/// <summary>
		/// The AI's buildings that can make units and have no unit on them, in
		/// reading order (row by row). One on terrain that some of its units can't stand on
		/// is left out: the purchase decision only knows the types of the buildings (#173).
		/// </summary>
		public static IEnumerable<Building> FreeProductionBuildings(Player ai, Battlefield battlefield, UnitCatalog catalog)
		{
			var occupied = new HashSet<Point>(battlefield.Units.Where(u => u.Life > 0).Select(u => u.Position));
			return battlefield.AllBuildings.Where(b => !occupied.Contains(b.Position) && IsProductionBuilding(b, ai, battlefield, catalog));
		}

		/// <summary>
		/// Whether a building (or null, for a tile without one) is one where a player can buy
		/// units, whoever stands on it: theirs, one that makes units, and on terrain all of those
		/// units can stand on (#173). AI units with nothing to do keep these free (#202).
		/// </summary>
		internal static bool IsProductionBuilding(Building building, Player player, Battlefield battlefield, UnitCatalog catalog) =>
			building != null && building.Player == player
			&& catalog.GetPrices(building.Type).Count is var made && made > 0
			&& catalog.GetPrices(building.Type, battlefield.TerrainAt(building.Position)).Count == made;

		/// <summary>What the purchase decision needs to know to choose the next purchase.</summary>
		/// <param name="ai">The player buying.</param>
		/// <param name="freeBuildings">The buildings where it can buy a unit now.</param>
		/// <param name="battlefield">The map, its units and its buildings.</param>
		/// <param name="options">The units it could buy, with their prices and buildings.</param>
		/// <param name="boughtThisTurn">The units already bought this turn, by category.</param>
		public static PurchaseRequest RequestFor(PlayerAI ai, IEnumerable<Building> freeBuildings,
			Battlefield battlefield, IReadOnlyList<UnitOption> options, UnitCounts boughtThisTurn = null)
		{
			var alive = battlefield.Units.Where(u => u.Life > 0).ToList();
			var own = alive.Where(u => u.Player == ai).ToList();
			var enemies = alive.Where(u => !ai.IsFriendOf(u.Player)).ToList();
			// Each enemy player is counted on its own: the AI measures itself against
			// the strongest, not against all of them added up (#97).
			var enemyPlayers = enemies
				.GroupBy(u => u.Player)
				.Select(units => UnitCounts.Of(units.Select(u => CategoryOf(u.MovementType))));
			// Units aboard a carrier aren't on the map, but still count (#50).
			var captureUnits = own.Count(u => u.CanCapture) + own.Sum(u => u.Cargo.Count(c => c.CanCapture));
			return new PurchaseRequest(
				ai.Money,
				freeBuildings.Select(b => b.Type.ToString()),
				options,
				UnitCounts.Of(own.Select(u => CategoryOf(u.MovementType))),
				enemyPlayers,
				enemies.Any(u => u.CanCapture),
				captureUnits,
				battlefield.AllBuildings.Count(b => b.CanBeCapturedBy(ai)),
				ai.BoughtCaptureUnitRecently,
				boughtThisTurn);
		}
	}
}
