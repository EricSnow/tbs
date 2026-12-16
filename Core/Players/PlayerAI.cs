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
	/// <summary>A player controlled by the computer: moves its units, then buys new ones.</summary>
	public class PlayerAI : Player
	{
		private readonly DecisionFactory _decisions;

		/// <summary>
		/// The AI's units as they were when it started playing them this turn, so a unit
		/// leaving <see cref="Player.Units"/> mid-turn can't make it skip another; null
		/// until the first unit of the turn plays.
		/// </summary>
		private List<Unit> _turnUnits;

		/// <summary>Index in <see cref="_turnUnits"/> of the next unit to play this turn.</summary>
		private int _nextUnit;

		/// <summary>
		/// Whether the AI bought a unit that can capture this turn (#50), or on its last
		/// turn while others play. Only a loaded game (#95) sets it from outside.
		/// </summary>
		internal bool BoughtCaptureUnitThisTurn { get; set; }

		/// <summary>Whether the AI bought a unit that can capture on its previous turn (#50).</summary>
		private bool _boughtCaptureUnitLastTurn;

		/// <summary>Buildings a unit that can capture is heading for this turn, one unit each (#50).</summary>
		private readonly HashSet<Building> _claimedBuildings = new HashSet<Building>();

		/// <summary>Creates a computer player with a number, a colour and starting money.</summary>
		public PlayerAI(int number, int version, int money = 0)
			: this(number, version, money, DecisionFactory.CreateDefault())
		{
		}

		/// <summary>Creates a computer player whose decisions come from <paramref name="decisions"/>.</summary>
		/// <param name="number">Player number, starting at 1.</param>
		/// <param name="version">Colour, starting at 1.</param>
		/// <param name="money">Starting money.</param>
		/// <param name="decisions">Where the AI's decisions come from, such as what to buy.</param>
		public PlayerAI(int number, int version, int money, DecisionFactory decisions)
			: base(number, version, money)
		{
			IsAI = true;
			_decisions = decisions ?? throw new ArgumentNullException(nameof(decisions));
		}

		/// <summary>
		/// Plays the AI's turn all at once: moves, attacks and captures with its units,
		/// then buys new units with its free production buildings.
		/// </summary>
		internal void Think(Terrain[,] terrain, Building[,] allBuildings, List<Unit> allUnits, UnitCatalog catalog)
		{
			StartTurn();
			while (PlayNextUnit(terrain, allBuildings, allUnits) != null)
			{
			}
			FinishTurn(terrain, allBuildings, allUnits, catalog);
		}

		/// <summary>
		/// Starts the AI's turn: <see cref="PlayNextUnit"/> starts again from its first
		/// unit, and this turn's purchases become last turn's.
		/// </summary>
		internal void StartTurn()
		{
			_turnUnits = null;
			_nextUnit = 0;
			_boughtCaptureUnitLastTurn = BoughtCaptureUnitThisTurn;
			BoughtCaptureUnitThisTurn = false;
			_claimedBuildings.Clear();
		}

		/// <summary>
		/// Whether the AI bought a unit that can capture this turn or on its own
		/// previous turn, so it buys at most one every other turn (#50).
		/// </summary>
		internal bool BoughtCaptureUnitRecently => BoughtCaptureUnitThisTurn || _boughtCaptureUnitLastTurn;

		/// <summary>Remembers a unit the AI bought this turn, for <see cref="BoughtCaptureUnitRecently"/>.</summary>
		internal void RecordPurchase(Unit unit)
		{
			if (unit.CanCapture)
				BoughtCaptureUnitThisTurn = true;
		}

		/// <summary>
		/// Plays the next of the AI's units that can still act this turn, so the turn can
		/// be shown one unit at a time (#22).
		/// </summary>
		/// <returns>The unit and where it started, or null once every unit has played.</returns>
		internal AIStep PlayNextUnit(Terrain[,] terrain, Building[,] allBuildings, List<Unit> allUnits)
		{
			// Taken here rather than in StartTurn, which a game that starts with the AI doesn't call.
			_turnUnits ??= Units.ToList();
			while (_nextUnit < _turnUnits.Count)
			{
				var u = _turnUnits[_nextUnit++];

				// Units destroyed or merged away earlier this turn are gone; units aboard a
				// carrier go where it goes; units that boarded or were dropped this turn are done.
				if (!Units.Contains(u) || u.Carrier != null || u.Moved)
					continue;

				var from = u.Position;
				PlayUnit(u, terrain, allBuildings, allUnits);
				return new AIStep(u, from);
			}
			return null;
		}

		/// <summary>
		/// Ends the AI's turn once its units have played: buys new units with its free
		/// production buildings.
		/// </summary>
		internal void FinishTurn(Terrain[,] terrain, Building[,] allBuildings, List<Unit> allUnits, UnitCatalog catalog)
		{
			// Buy after moving, so new units wait until next turn and units that
			// stood on a factory no longer block it. A carrier for units that want a
			// lift comes first (#47).
			var carrier = AITransport.BuyCarrier(this, terrain, allBuildings, allUnits, catalog);
			if (carrier != null)
				RecordPurchase(carrier);
			AIPurchasing.BuyUnits(this, allBuildings, allUnits, _decisions, catalog);
		}

		/// <summary>Plays one unit's turn: it captures, attacks, heals, advances or defends.</summary>
		private void PlayUnit(Unit u, Terrain[,] terrain, Building[,] allBuildings, List<Unit> allUnits)
		{
			// A loaded carrier takes its passengers towards something to capture (#47).
			if (u.Cargo.Count > 0)
			{
				AITransport.MoveLoaded(u, terrain, allBuildings, allUnits);
				return;
			}

			// An empty carrier goes to fetch a unit that wants a lift.
			var pickUp = AITransport.PickUpTile(u, terrain, allBuildings, allUnits);
			if (pickUp.HasValue)
			{
				u.Move(pickUp.Value);
				u.Defend();
				return;
			}

			// Where the unit can get to this turn, worked out once for all the checks
			// below (#12). Nothing else moves until this unit does.
			var reach = new MovementRange(terrain, allUnits, u, u.MovingDistance);

			if (u.CanCapture)
			{
				// Standing on a building to capture (one it made neutral last turn, say):
				// capture it where it is.
				var here = allBuildings[(int)u.Position.Y, (int)u.Position.X];
				if (here != null && here.Player != this)
				{
					u.Capture(here);
					return;
				}

				// Search for capturable buildings in range
				Building building = null;
				Vector2? bPos = null;
				for (var y = 0; y < allBuildings.GetLength(0); ++y)
					for (var x = 0; x < allBuildings.GetLength(1); ++x)
						if (allBuildings[y, x] != null
							&& allBuildings[y, x].Player != this
							&& reach.CanReach(new Point(x, y))
							&& u.CanMove(new Vector2(x, y), terrain, allUnits))
						{
							bPos = new Vector2(x, y);
							building = allBuildings[y, x];
						}
				if (building != null)
				{
					u.Move(bPos.Value);
					u.Capture(building);
					return;
				}

				// Nothing to capture nearby: board a carrier in reach, if any.
				if (AITransport.NeedsLift(u, terrain, allBuildings, allUnits))
				{
					var carrier = AITransport.CarrierInReach(u, terrain, allUnits);
					if (carrier != null)
					{
						AITransport.Board(u, carrier, allUnits);
						return;
					}
				}
			}

			// A unit that can capture would rather head for a building than fight,
			// unless it would be attacked there anyway or is a Mech next to a vehicle (#50).
			(Building Target, Vector2? Stop) plan = (null, null);
			Func<Unit, bool> mayAttack = null;
			if (u.CanCapture)
			{
				plan = AICapture.PlanTowardsABuilding(u, terrain, allBuildings, allUnits, _claimedBuildings);
				mayAttack = AICapture.Targets(u, plan, terrain, allBuildings, allUnits);
			}

			// Ennemies in range
			Unit foe = null;
			Vector2? go = null;
			var damage = 0;
			foreach (var v in allUnits.Where(v => v.Player != this && (mayAttack == null || mayAttack(v))))
			{
				var d = AttackScore(u, v, terrain, allBuildings);
				if (u.InRange(v) && d > damage && d >= 10)
				{
					foe = v;
					go = null;
					damage = d;
				}
				else
				{
					var ext = u.InExtandedRange(v, reach);
					if (ext.HasValue && u.CanMoveAndAttack()
						&& u.CanMove(ext.Value, terrain, allUnits)
						&& d > damage && d >= 10)
					{
						foe = v;
						go = ext;
						damage = d;
					}
				}
			}

			// Attack weakest ennemy in range
			if (foe != null)
			{
				if (go.HasValue)
					u.Move(go.Value);
				u.Attack(foe, terrain, allBuildings);
				if (foe.Life <= 0)
					allUnits.Remove(foe);
				if (u.Life <= 0)
					allUnits.Remove(u);
				return;
			}

			// Heal itself if possible and necessary
			if (u.Life <= 90)
			{
				// If already on a friendly building, don't move
				var under = allBuildings[(int)u.Position.Y, (int)u.Position.X];
				if (under != null && under.Player == this)
				{
					u.Defend();
					return;
				}

				// Search for ally building in range
				Vector2? hPos = null;
				for (var y = 0; y < allBuildings.GetLength(0); ++y)
					for (var x = 0; x < allBuildings.GetLength(1); ++x)
						if (allBuildings[y, x] != null
							&& allBuildings[y, x].Player == this
							&& reach.CanReach(new Point(x, y))
							&& u.CanMove(new Vector2(x, y), terrain, allUnits))
							hPos = new Vector2(x, y);
				if (hPos.HasValue)
				{
					u.Move(hPos.Value);
					u.Defend();
					return;
				}
			}

			// A unit that can capture heads for the nearest building to capture
			// instead of the enemy headquarters (#50).
			if (plan.Target != null)
			{
				AICapture.Follow(u, plan, _claimedBuildings);
				u.Defend();
				return;
			}

			// Move closer to ennemy base if possible
			Building ennemyBase = null;
			Point? ennemyBasePos = null;
			for (var y = 0; y < allBuildings.GetLength(0); ++y)
				for (var x = 0; x < allBuildings.GetLength(1); ++x)
					if (allBuildings[y, x] != null
						&& allBuildings[y, x].Player != this
						&& allBuildings[y, x].Type == "Headquarter")
					{
						ennemyBasePos = new Point(x, y);
						ennemyBase = allBuildings[y, x];
						break;
					}

			// If the ennemy hasn't been beaten yet
			if (ennemyBase != null)
			{
				var dist = Math.Abs(u.Position.X - ennemyBasePos.Value.X) + Math.Abs(u.Position.Y - ennemyBasePos.Value.Y);

				// Move closer but not on the base itself
				if (ennemyBase != null && dist > 1)
				{
					var pf = new AStar(terrain, allUnits, u);
					var nodes = pf.FindPath(
						new Point((int)u.Position.X, (int)u.Position.Y),
						ennemyBasePos.Value,
						0, true, true);
					while (nodes != null && nodes.Any()
						   && (nodes.Last().DistanceTraveled > u.MovingDistance
							   || !u.CanMove(new Vector2(nodes.Last().Position.X, nodes.Last().Position.Y), terrain, allUnits)
							   || Math.Abs(nodes.Last().Position.X - ennemyBasePos.Value.X)
							   + Math.Abs(nodes.Last().Position.Y - ennemyBasePos.Value.Y) < 0.1))
					{
						nodes.RemoveAt(nodes.Count - 1);
					}
					if (nodes != null && nodes.Any())
					{
						u.Move(new Vector2(nodes.Last().Position.X, nodes.Last().Position.Y));
						u.Defend();
						return;
					}
				}
				else if (ennemyBase != null && dist < 0.1 && Headquarter != null)
				{
					var pf = new AStar(terrain, allUnits, u);
					var nodes = pf.FindIntermediatePath(
						new Point((int)u.Position.X, (int)u.Position.Y),
						new Point((int)Headquarter.Position.X, (int)Headquarter.Position.Y),
						u.MovingDistance);
					while (nodes != null && nodes.Any()
						&& nodes.First().DistanceTraveled <= u.MovingDistance
						&& !u.CanMove(new Vector2(nodes.First().Position.X, nodes.First().Position.Y), terrain, allUnits))
					{
						nodes.RemoveAt(0);
					}
					if (nodes != null && nodes.Any() && nodes.First().DistanceTraveled <= u.MovingDistance
						&& u.CanMove(new Vector2(nodes.First().Position.X, nodes.First().Position.Y), terrain, allUnits))
					{
						u.Move(new Vector2(nodes.First().Position.X, nodes.First().Position.Y));
						u.Defend();
						return;
					}
				}
			}

			// In other cases stay and defend (#51)
			u.Defend();
		}

		/// <summary>
		/// How much the AI wants this attack (more is better; under 10 it doesn't attack).
		/// Usually the damage done. A unit used up by attacking (the Cruise Missile) is
		/// worth the value it destroys instead (damage × the target's price), and only
		/// on a target worth at least half its own price, so it isn't wasted.
		/// </summary>
		internal static int AttackScore(Unit attacker, Unit target, Terrain[,] terrain, Building[,] buildings)
		{
			var damage = attacker.Damage(target, terrain, buildings);
			if (!attacker.Definition.DestroyedAfterAttacking)
				return damage;
			if (target.Price * 2 < attacker.Price)
				return 0;
			return Math.Min(damage, target.Life) * target.Price / 100;
		}
	}
}