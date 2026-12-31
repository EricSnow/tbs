using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.AI;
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
		/// <summary>A unit with this much life or less goes to heal.</summary>
		private const int LifeToHealAt = 90;

		private readonly Unit _unit;
		private readonly Battlefield _battlefield;
		private readonly UnitCatalog _catalog;
		private readonly ISet<Building> _claimedBuildings;
		private readonly IDecision<AttackRequest, AttackResponse> _attack;
		private readonly IDecision<ServiceRequest, ServiceResponse> _service;
		private MovementRange _reach;
		private (Building Target, Point? Stop)? _capturePlan;

		/// <summary>Prepares the turn of a unit that is on the map and hasn't moved.</summary>
		/// <param name="unit">The unit to play.</param>
		/// <param name="battlefield">The map; units that leave it or come back to it are removed or added.</param>
		/// <param name="catalog">The unit types of the game, for which buildings make units (#202).</param>
		/// <param name="claimedBuildings">Buildings the player's other units are heading for this turn; this one adds its own.</param>
		/// <param name="attack">Chooses which attack to make, if any (#176).</param>
		/// <param name="service">Decides whether the unit goes back for repairs and ammo (#201).</param>
		internal AIUnitTurn(Unit unit, Battlefield battlefield, UnitCatalog catalog, ISet<Building> claimedBuildings,
			IDecision<AttackRequest, AttackResponse> attack, IDecision<ServiceRequest, ServiceResponse> service)
		{
			_unit = unit;
			_battlefield = battlefield;
			_catalog = catalog;
			_claimedBuildings = claimedBuildings;
			_attack = attack;
			_service = service;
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

		/// <summary>
		/// Plays the unit's turn. With nothing better to do, it stays and defends (#51), but
		/// not on one of its player's production buildings (#202).
		/// </summary>
		internal void Play()
		{
			if (DeliverPassengers() || FetchPassenger() || Capture() || BoardCarrier()
				|| Refuel() || GoBackForService() || Attack() || Heal() || HeadForBuilding() || MeetCarrier() || AdvanceOnHeadquarters()
				|| LeaveProductionBuilding())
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

		/// <summary>With nothing to capture nearby, boards a carrier in reach that can take it to something (#47, #165).</summary>
		private bool BoardCarrier()
		{
			if (!AITransport.NeedsLift(_unit, _battlefield))
				return false;
			var carrier = AITransport.CarrierInReach(_unit, Reach, _battlefield);
			if (carrier == null)
				return false;
			MoveTo(carrier.Position);
			_battlefield.Board(_unit, carrier);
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
			var (building, cost) = NearestServicing();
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
		/// A unit the service decision sends back (#201), out of ammo or badly damaged, heads
		/// for the nearest building that services it, however many turns away, or waits on
		/// one it stands on, rather than hold the front for others (#177). One that can't get
		/// to any fights on.
		/// </summary>
		private bool GoBackForService()
		{
			if (!_service.Decide(new ServiceRequest(_unit.Life, OutOfAmmo)).GoBack)
				return false;
			var (building, _) = NearestServicing();
			if (building == null)
				return false;
			if (building.Position == _unit.Position)
			{
				_unit.Defend();
				return true;
			}
			return MoveAndDefend(Reach.CanReach(building.Position) ? building.Position : TileTowards(building.Position));
		}

		/// <summary>Whether the unit's main weapon has no shots left; its machine gun, if any, may still fire.</summary>
		private bool OutOfAmmo => _unit.MainWeapon != Weapon.None && _unit.Ammo == 0;

		/// <summary>
		/// The free building that services the unit and costs it the least gas to get to, with
		/// that cost, or null when it has too little gas for any. Moving uses as much gas as
		/// it costs, so no building further than its gas can be got to at all.
		/// </summary>
		private (Building Building, int Cost) NearestServicing()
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
			_battlefield.Attack(_unit, target);
			return true;
		}

		/// <summary>
		/// The attack <see cref="AttackDecision"/> chooses (#176) among every enemy in reach
		/// and every tile to attack each from, and that tile, or null to attack from where the
		/// unit stands. The enemy is null when no attack is worth making.
		/// </summary>
		private (Unit Target, Point? From) BestTarget()
		{
			// A unit that can capture would rather head for a building than fight,
			// unless it would be attacked there anyway or is a Mech next to a vehicle (#50).
			var mayAttack = AICapture.Targets(_unit, CapturePlan, _battlefield);

			var attacks = new List<(Unit Target, Point? From)>();
			var options = new List<AttackOption>();
			foreach (var enemy in _battlefield.Units.Where(u => !_unit.Player.IsFriendOf(u.Player) && _unit.CanHurt(u) && (mayAttack == null || mayAttack(u))))
				foreach (var from in TilesToAttackFrom(enemy))
				{
					var forecast = _unit.Forecast(enemy, from ?? _unit.Position, _battlefield);
					attacks.Add((enemy, from));
					options.Add(new AttackOption(forecast.Dealt, forecast.Taken, enemy.Life, enemy.Price, _unit.Price)
					{
						AttackerDestroyed = _unit.Definition.DestroyedAfterAttacking,
						TargetOnOwnHeadquarters = enemy.Position == _unit.Player.Headquarter?.Position,
					});
				}

			var choice = _attack.Decide(new AttackRequest(options)).Choice;
			return choice.HasValue ? attacks[choice.Value] : (null, null);
		}

		/// <summary>
		/// Where the unit can attack an enemy from this turn, in the order ties go: null for
		/// where it stands, if the enemy is in range; then, for a unit that can move and attack,
		/// each free tile beside the enemy that it can get to, row by row.
		/// </summary>
		private IEnumerable<Point?> TilesToAttackFrom(Unit enemy)
		{
			if (_unit.InRange(enemy))
				yield return null;
			if (!_unit.CanMoveAndAttack())
				yield break;
			var (x, y) = (enemy.Position.X, enemy.Position.Y);
			foreach (var tile in new[] { new Point(x, y - 1), new Point(x - 1, y), new Point(x + 1, y), new Point(x, y + 1) })
				if (tile != _unit.Position && Reach.CanStopOn(tile) && CanStopOn(tile))
					yield return tile;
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
		/// With no building it can walk to, goes to where a carrier can pick it up (#165), and
		/// waits within reach of that tile rather than on it, so the carrier can stop there.
		/// </summary>
		private bool MeetCarrier()
		{
			if (!AITransport.NeedsLift(_unit, _battlefield) || AITransport.MeetingTile(_unit, _battlefield) is not Point meeting)
				return false;
			Point? stop = meeting == _unit.Position ? TileAside()
				: Reach.CanReach(meeting) ? null
				: TileTowards(meeting);
			if (!MoveAndDefend(stop))
				_unit.Defend();
			return true;
		}

		/// <summary>The nearest other tile the unit can stop on this turn and that fits, if a test is given; or null.</summary>
		private Point? TileAside(Func<Point, bool> fits = null) =>
			Reach.Tiles
				.Where(t => t != _unit.Position && CanStopOn(t) && (fits == null || fits(t)))
				.OrderBy(t => _unit.GasTo(t, Reach))
				.ThenBy(t => t.Y)
				.ThenBy(t => t.X)
				.Select(t => (Point?)t)
				.FirstOrDefault();

		/// <summary>
		/// Moves closer to the enemy headquarters, but not onto it; a unit already on it
		/// steps off, so it doesn't keep others from capturing it. It doesn't stop on one of
		/// its player's production buildings either (#202).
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
				: TileTowards(headquarters.Position, t => !IsOwnProductionBuilding(t)));
		}

		/// <summary>
		/// A unit with nothing to do on one of its player's production buildings steps aside to
		/// the nearest tile that isn't one, so the AI can still buy units there (#202, #177).
		/// With no such tile in reach, it stays.
		/// </summary>
		private bool LeaveProductionBuilding() =>
			IsOwnProductionBuilding(_unit.Position) && MoveAndDefend(TileAside(t => !IsOwnProductionBuilding(t)));

		/// <summary>Whether a tile has one of the unit's player's buildings that it can buy units at.</summary>
		private bool IsOwnProductionBuilding(Point tile) =>
			AIPurchasing.IsProductionBuilding(_battlefield.BuildingAt(tile), _unit.Player, _battlefield, _catalog);

		/// <summary>
		/// Whether somebody still has a headquarters to lose: its owner or, when it was just
		/// made neutral, the player who started with it, unless they are out of the game.
		/// </summary>
		private static bool IsWorthAdvancingOn(Building headquarters) =>
			headquarters.Player != null || headquarters.HomePlayer?.Defeated == false;

		/// <summary>
		/// The furthest tile towards a destination (an enemy headquarters, say) that the unit
		/// can stop on this turn and that fits, if a test is given; or null.
		/// </summary>
		private Point? TileTowards(Point destination, Func<Point, bool> fits = null)
		{
			// The search may go through enemies, so the AI still knows which way to head
			// when they block the way; but the unit itself stops before the first one, as a
			// player's unit must (#136).
			return new AStar(_battlefield, _unit)
				.FindPath(_unit.Position, destination, rules: new PathRules { ThroughEnemies = true })
				?.TakeWhile(n => !n.Occupied)
				.LastOrDefault(n => n.DistanceTraveled <= _unit.MoveBudget
					&& n.Position != destination && CanStopOn(n.Position) && (fits == null || fits(n.Position)))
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
