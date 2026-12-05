using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.AI;

namespace TBS
{
	/// <summary>
	/// Lets an AI player buy units (issue #23): turns the game state into
	/// <see cref="PurchaseRequest"/>s for the <c>TBS.AI</c> purchase decision and
	/// carries out its answers with a <see cref="PurchaseHandler"/>.
	/// </summary>
	internal static class AIPurchasing
	{
		/// <summary>
		/// Buys units for an AI at each of its free production buildings, one
		/// decision per building, while the decisions say to and the money lasts.
		/// Call after the AI has moved its units, so bought units wait until next
		/// turn and units no longer block the buildings they stood on.
		/// </summary>
		/// <returns>The units bought.</returns>
		public static List<Unit> BuyUnits(Player ai, Building[,] buildings, List<Unit> allUnits, DecisionFactory decisions)
		{
			var decision = decisions.Create<PurchaseRequest, PurchaseResponse>(PurchaseDecision.DecisionName);
			var options = Options();
			var bought = new List<Unit>();
			foreach (var building in FreeProductionBuildings(ai, buildings, allUnits).ToList())
			{
				var request = RequestFor(ai, building, FreeProductionBuildings(ai, buildings, allUnits), allUnits, options);
				var handler = new PurchaseHandler(ai, building, allUnits);
				if (handler.Handle(decision.Decide(request)))
					bought.Add(handler.Bought);
			}
			return bought;
		}

		/// <summary>The category of a unit, from how it moves.</summary>
		public static UnitCategory CategoryOf(Unit.MoveType movement)
		{
			switch (movement)
			{
				case Unit.MoveType.Air:
					return UnitCategory.Air;
				case Unit.MoveType.Ship:
				case Unit.MoveType.Transport:
					return UnitCategory.Sea;
				default:
					return UnitCategory.Land;
			}
		}

		/// <summary>
		/// Every unit a building can make, from the unit data, with the stats used to
		/// choose between units of the same price.
		/// </summary>
		public static IReadOnlyList<UnitOption> Options()
		{
			var probe = new Player(0, 1);
			return GameData.BuildingTypes
				.SelectMany(building => UnitCreator.GetPrices(building).Select(price =>
				{
					var unit = UnitCreator.Unit(price.Key, probe, Vector2.Zero);
					return new UnitOption(price.Key, CategoryOf(unit.MovementType), price.Value, building)
					{
						Attack = AttackValue(price.Key),
						Toughness = Toughness(price.Key),
						Movement = unit.MovingDistance,
					};
				}))
				.ToList();
		}

		/// <summary>
		/// How hard a unit type hits: the average base damage of its best weapon
		/// against every unit type, counting 0 for those it can't hurt. Units have no
		/// single attack value, so it comes from the damage chart.
		/// </summary>
		public static double AttackValue(string type)
		{
			var all = UnitCreator.Types.ToList();
			return all.Count == 0 ? 0 : all.Average(defender => UnitCreator.BaseDamage(type, defender));
		}

		/// <summary>
		/// How many hits a unit type can take: full health (100) divided by the
		/// average base damage it takes from the unit types that can hurt it.
		/// Units nothing can hurt get <see cref="double.MaxValue"/>.
		/// </summary>
		public static double Toughness(string type)
		{
			var damages = UnitCreator.Types.Select(attacker => UnitCreator.BaseDamage(attacker, type)).Where(d => d > 0).ToList();
			return damages.Count == 0 ? double.MaxValue : 100.0 / damages.Average();
		}

		/// <summary>
		/// The AI's buildings that can make units and have no unit on them, in
		/// reading order (row by row).
		/// </summary>
		public static IEnumerable<Building> FreeProductionBuildings(Player ai, Building[,] buildings, IEnumerable<Unit> allUnits)
		{
			var occupied = new HashSet<Vector2>(allUnits.Where(u => u.Life > 0).Select(u => u.Position));
			for (var y = 0; y < buildings.GetLength(0); ++y)
				for (var x = 0; x < buildings.GetLength(1); ++x)
				{
					var building = buildings[y, x];
					if (building != null && building.Player == ai
						&& !occupied.Contains(building.Position)
						&& UnitCreator.GetPrices(building.Type).Count > 0)
						yield return building;
				}
		}

		/// <summary>What the purchase decision needs to know to buy at one building.</summary>
		public static PurchaseRequest RequestFor(Player ai, Building building, IEnumerable<Building> freeBuildings,
			IEnumerable<Unit> allUnits, IReadOnlyList<UnitOption> options)
		{
			var alive = allUnits.Where(u => u.Life > 0).ToList();
			var enemies = alive.Where(u => u.Player != ai).ToList();
			return new PurchaseRequest(
				ai.Money,
				building.Type,
				freeBuildings.Select(b => b.Type),
				options,
				UnitCounts.Of(alive.Where(u => u.Player == ai).Select(u => CategoryOf(u.MovementType))),
				UnitCounts.Of(enemies.Select(u => CategoryOf(u.MovementType))),
				enemies.Any(u => u.CanCapture));
		}
	}

	/// <summary>
	/// Carries out a purchase decision at one building: pays, and puts the new
	/// unit on the building. Like units the player buys, it can't move until next turn.
	/// </summary>
	internal sealed class PurchaseHandler : DecisionHandler<PurchaseResponse>
	{
		private readonly Player _ai;
		private readonly Building _building;
		private readonly List<Unit> _allUnits;

		public PurchaseHandler(Player ai, Building building, List<Unit> allUnits)
		{
			_ai = ai;
			_building = building;
			_allUnits = allUnits;
		}

		/// <summary>The unit bought, once applied.</summary>
		public Unit Bought { get; private set; }

		/// <summary>The building must still be the AI's and free, the unit made there, and affordable.</summary>
		protected override bool CanApply(PurchaseResponse response) =>
			_building.Player == _ai
			&& response.Unit.Building == _building.Type
			&& _ai.Money >= response.Unit.Price
			&& !_allUnits.Any(u => u.Life > 0 && u.Position == _building.Position);

		protected override void Apply(PurchaseResponse response)
		{
			Bought = UnitCreator.Unit(response.Unit.Type, _ai, _building.Position, true);
			Bought.Moved = true;
			_allUnits.Add(Bought);
		}
	}
}
