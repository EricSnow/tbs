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
	/// One AI unit's turn (#133). <see cref="Play"/> lists what the unit may do, the most
	/// important first; each step is a method that returns whether it used the turn.
	/// </summary>
	internal sealed class AIUnitTurn
	{
		/// <summary>The lowest <see cref="PlayerAI.AttackScore"/> worth attacking for.</summary>
		private const int MinAttackScore = 10;

		/// <summary>A unit with this much life or less goes to heal.</summary>
		private const int LifeToHealAt = 90;

		private readonly Unit _unit;
		private readonly Battlefield _battlefield;
		private readonly ISet<Building> _claimedBuildings;
		private MovementRange _reach;
		private (Building Target, Point? Stop)? _capturePlan;

		/// <summary>Prepares the turn of a unit that is on the map and hasn't moved.</summary>
		/// <param name="unit">The unit to play.</param>
		/// <param name="battlefield">The map; units that leave it or come back to it are removed or added.</param>
		/// <param name="claimedBuildings">Buildings the player's other units are heading for this turn; this one adds its own.</param>
		internal AIUnitTurn(Unit unit, Battlefield battlefield, ISet<Building> claimedBuildings)
		{
			_unit = unit;
			_battlefield = battlefield;
			_claimedBuildings = claimedBuildings;
		}

		/// <summary>
		/// Where the unit can get to this turn, worked out once for all the steps (#12).
		/// Nothing else moves until this unit does.
		/// </summary>
		private MovementRange Reach => _reach ??= new MovementRange(_battlefield, _unit, _unit.MoveBudget);

		/// <summary>The building the unit would head for to capture, and where it would stop this turn (#50).</summary>
		private (Building Target, Point? Stop) CapturePlan => _capturePlan ??= _unit.CanCapture
			? AICapture.PlanTowardsABuilding(_unit, _battlefield, _claimedBuildings)
			: (null, null);

		/// <summary>The building under the unit, or null.</summary>
		private Building BuildingHere => _battlefield.BuildingAt(_unit.Position);

		/// <summary>Plays the unit's turn. With nothing better to do, it stays and defends (#51).</summary>
		internal void Play()
		{
			if (DeliverPassengers() || FetchPassenger() || Capture() || BoardCarrier()
				|| Refuel() || Attack() || Heal() || HeadForBuilding() || AdvanceOnHeadquarters())
				return;
			_unit.Defend();
		}

		/// <summary>A loaded carrier takes its passengers towards something to capture (#47).</summary>
		private bool DeliverPassengers()
		{
			if (_unit.Cargo.Count == 0)
				return false;
			AITransport.MoveLoaded(_unit, _battlefield);
			return true;
		}

		/// <summary>An empty carrier goes to fetch a unit that wants a lift (#47).</summary>
		private bool FetchPassenger() =>
			MoveAndDefend(AITransport.PickUpTile(_unit, _battlefield));

		/// <summary>
		/// Captures the building the unit stands on (one it made neutral last turn, say),
		/// or else one in reach.
		/// </summary>
		private bool Capture()
		{
			if (!_unit.CanCapture)
				return false;
			if (BuildingHere?.CanBeCapturedBy(_unit.Player) == true)
			{
				_unit.Capture(BuildingHere);
				return true;
			}

			var building = LastInReach(b => b.CanBeCapturedBy(_unit.Player));
			if (building == null)
				return false;
			MoveTo(building.Position);
			_unit.Capture(building);
			return true;
		}

		/// <summary>With nothing to capture nearby, boards a carrier in reach (#47).</summary>
		private bool BoardCarrier()
		{
			if (!AITransport.NeedsLift(_unit, _battlefield))
				return false;
			var carrier = AITransport.CarrierInReach(_unit, Reach, _battlefield.Units);
			if (carrier == null)
				return false;
			MoveTo(carrier.Position);
			AITransport.Board(_unit, carrier, _battlefield.Units);
			return true;
		}

		/// <summary>
		/// An aircraft (#151) heads for the nearest of its player's buildings that refuels it,
		/// when spending this turn elsewhere could leave it without the gas to get there after
		/// another day's gas. One that can't get to any keeps fighting.
		/// </summary>
		private bool Refuel()
		{
			var gasPerDay = _unit.Definition.GasPerDay;
			if (gasPerDay == 0)
				return false;
			var (building, cost) = NearestRefuelling();
			if (building == null || _unit.Gas - _unit.MoveBudget - gasPerDay >= cost)
				return false;
			if (cost == 0)
			{
				_unit.Defend();
				return true;
			}
			return MoveAndDefend(Reach.CanReach(building.Position) ? building.Position : TileTowards(building.Position));
		}

		/// <summary>
		/// The free building that services the unit and costs it the least gas to get to, with
		/// that cost, or null when it has too little gas for any.
		/// </summary>
		private (Building Building, int Cost) NearestRefuelling()
		{
			var tank = new MovementRange(_battlefield, _unit, _unit.Gas);
			(Building Building, int Cost) nearest = (null, int.MaxValue);
			foreach (var building in _battlefield.AllBuildings)
				if (_unit.IsServicedBy(building) && (building.Position == _unit.Position || CanStopOn(building.Position))
					&& tank.TryGetCost(building.Position, out var cost) && cost < nearest.Cost)
					nearest = (building, cost);
			return nearest;
		}

		/// <summary>Attacks the enemy with the best score, moving next to it first if needed.</summary>
		private bool Attack()
		{
			var (target, from) = BestTarget();
			if (target == null)
				return false;
			if (from.HasValue)
				MoveTo(from.Value);
			_unit.Attack(target, _battlefield);
			if (target.Life <= 0)
				_battlefield.Units.Remove(target);
			if (_unit.Life <= 0)
				_battlefield.Units.Remove(_unit);
			return true;
		}

		/// <summary>
		/// The enemy in reach with the best score, the first one if several tie, and the tile
		/// to attack it from, or null to attack from where the unit stands. The enemy is null
		/// when none is worth attacking.
		/// </summary>
		private (Unit Target, Point? From) BestTarget()
		{
			// A unit that can capture would rather head for a building than fight,
			// unless it would be attacked there anyway or is a Mech next to a vehicle (#50).
			var mayAttack = AICapture.Targets(_unit, CapturePlan, _battlefield);

			(Unit Target, Point? From) best = (null, null);
			var bestScore = MinAttackScore - 1;
			foreach (var enemy in _battlefield.Units.Where(u => !_unit.Player.IsFriendOf(u.Player) && (mayAttack == null || mayAttack(u))))
			{
				var score = PlayerAI.AttackScore(_unit, enemy, _battlefield);
				if (score <= bestScore)
					continue;
				if (_unit.InRange(enemy))
					best = (enemy, null);
				else if (_unit.CanMoveAndAttack() && _unit.InExtandedRange(enemy, Reach) is Point tile && CanStopOn(tile))
					best = (enemy, tile);
				else
					continue;
				bestScore = score;
			}
			return best;
		}

		/// <summary>
		/// A damaged unit waits on a building that heals it, or moves to one in reach. Other
		/// buildings don't count: a damaged aircraft would wait on a City forever (#111).
		/// </summary>
		private bool Heal()
		{
			if (_unit.Life > LifeToHealAt)
				return false;
			if (!_unit.IsServicedBy(BuildingHere))
				return MoveAndDefend(LastInReach(_unit.IsServicedBy)?.Position);
			_unit.Defend();
			return true;
		}

		/// <summary>
		/// A unit that can capture heads for the nearest building to capture instead of the
		/// enemy headquarters (#50).
		/// </summary>
		private bool HeadForBuilding()
		{
			if (CapturePlan.Target == null)
				return false;
			AICapture.Follow(_unit, CapturePlan, _claimedBuildings, _battlefield);
			_unit.Defend();
			return true;
		}

		/// <summary>
		/// Moves closer to the enemy headquarters, but not onto it; a unit already on it
		/// steps off, so it doesn't keep others from capturing it.
		/// </summary>
		private bool AdvanceOnHeadquarters()
		{
			// The lowest one on the map, then the leftmost; an ally's doesn't count (#127).
			var headquarters = _battlefield.AllBuildings
				.Where(b => b.Type == BuildingType.Headquarter && b.CanBeCapturedBy(_unit.Player) && IsWorthAdvancingOn(b))
				.OrderByDescending(b => b.Position.Y)
				.FirstOrDefault();
			if (headquarters == null)
				return false;
			return MoveAndDefend(headquarters.Position == _unit.Position
				? TileTowardsHome()
				: TileTowards(headquarters.Position));
		}

		/// <summary>
		/// Whether somebody still has a headquarters to lose: its owner or, when it was just
		/// made neutral, the player who started with it, unless they are out of the game.
		/// </summary>
		private static bool IsWorthAdvancingOn(Building headquarters) =>
			headquarters.Player != null || headquarters.HomePlayer?.Defeated == false;

		/// <summary>The furthest tile towards a destination (an enemy headquarters, say) that the unit can stop on this turn, or null.</summary>
		private Point? TileTowards(Point destination)
		{
			// The search may go through enemies, so the AI still knows which way to head
			// when they block the way; but the unit itself stops before the first one, as a
			// player's unit must (#136).
			return new AStar(_battlefield, _unit)
				.FindPath(_unit.Position, destination, rules: new PathRules { ThroughEnemies = true })
				?.TakeWhile(n => !n.Occupied)
				.LastOrDefault(n => n.DistanceTraveled <= _unit.MoveBudget
					&& n.Position != destination && CanStopOn(n.Position))
				?.Position;
		}

		/// <summary>The nearest tile on the way to the AI's own headquarters that the unit can stop on this turn, or null.</summary>
		private Point? TileTowardsHome()
		{
			if (_unit.Player.Headquarter == null)
				return null;

			// Not FindPath: it finds nothing when home can't be reached, over the sea for
			// example, and the unit would never step off the enemy headquarters.
			return new AStar(_battlefield, _unit)
				.FindIntermediatePath(_unit.Position, _unit.Player.Headquarter.Position, _unit.MoveBudget)
				?.FirstOrDefault(n => n.DistanceTraveled <= _unit.MoveBudget && CanStopOn(n.Position))
				?.Position;
		}

		/// <summary>The last building, row by row, that fits and that the unit can stop on this turn, or null.</summary>
		private Building LastInReach(Func<Building, bool> fits) =>
			_battlefield.AllBuildings.LastOrDefault(b => fits(b) && Reach.CanReach(b.Position) && CanStopOn(b.Position));

		/// <summary>Whether the unit could stand on a tile: terrain it can enter, with no unit on it.</summary>
		private bool CanStopOn(Point tile) => _unit.CanMove(tile, _battlefield);

		/// <summary>Moves the unit to a tile to defend there, if there is one. Returns whether it did.</summary>
		private bool MoveAndDefend(Point? tile)
		{
			if (!tile.HasValue)
				return false;
			MoveTo(tile.Value);
			_unit.Defend();
			return true;
		}

		/// <summary>Moves the unit to a tile in <see cref="Reach"/>, using the gas the move costs (#151).</summary>
		private void MoveTo(Point tile) => _unit.Move(tile, _unit.GasTo(tile, Reach));
	}
}
