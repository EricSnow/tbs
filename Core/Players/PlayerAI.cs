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
		/// Plays the AI's turn: moves, attacks and captures with its units, then buys
		/// new units with its free production buildings.
		/// </summary>
		internal void Think(Terrain[,] terrain, Building[,] allBuildings, List<Unit> allUnits)
		{
			MoveUnits(terrain, allBuildings, allUnits);

			// Buy after moving, so new units wait until next turn and units that
			// stood on a factory no longer block it. A carrier for units that want a
			// lift comes first (#47).
			AITransport.BuyCarrier(this, terrain, allBuildings, allUnits);
			AIPurchasing.BuyUnits(this, allBuildings, allUnits, _decisions);
		}

		private void MoveUnits(Terrain[,] terrain, Building[,] allBuildings, List<Unit> allUnits)
		{
			for (var i = 0; i < Units.Count; ++i)
			{
				var u = Units[i];

				// Units aboard a carrier go where it goes; units that boarded or were
				// dropped this turn are done.
				if (u.Carrier != null || u.Moved)
					continue;

				// A loaded carrier takes its passengers towards something to capture (#47).
				if (u.Cargo.Count > 0)
				{
					AITransport.MoveLoaded(u, terrain, allBuildings, allUnits);
					continue;
				}

				// An empty carrier goes to fetch a unit that wants a lift.
				var pickUp = AITransport.PickUpTile(u, terrain, allBuildings, allUnits);
				if (pickUp.HasValue)
				{
					u.Move(pickUp.Value);
					u.Defend();
					continue;
				}

				if (u.CanCapture)
				{
					// Continue capturing if already
					if (u.Capturing != null)
					{
						u.Capture(u.Capturing);
						continue;
					}

					// Search for capturable buildings in range
					Building building = null;
					Vector2? bPos = null;
					for (var y = 0; y < allBuildings.GetLength(0); ++y)
						for (var x = 0; x < allBuildings.GetLength(1); ++x)
							if (allBuildings[y, x] != null
								&& allBuildings[y, x].Player != this
								&& u.CanMove(new Vector2(x, y), terrain, allUnits))
							{
								var pf = new AStar(terrain, allUnits, u);
								var nodes = pf.FindPath(new Point((int)u.Position.X, (int)u.Position.Y), new Point(x, y));
								if (nodes != null && nodes.Any() && nodes.Last().DistanceTraveled <= u.MovingDistance)
								{
									bPos = new Vector2(x, y);
									building = allBuildings[y, x];
								}
							}
					if (building != null)
					{
						u.Move(bPos.Value);
						u.Capture(building);
						continue;
					}

					// Nothing to capture nearby: board a carrier in reach, if any.
					if (AITransport.NeedsLift(u, terrain, allBuildings, allUnits))
					{
						var carrier = AITransport.CarrierInReach(u, terrain, allUnits);
						if (carrier != null)
						{
							AITransport.Board(u, carrier, allUnits);
							continue;
						}
					}
				}

				// Ennemies in range
				Unit foe = null;
				Vector2? go = null;
				var damage = 0;
				foreach (var v in allUnits.Where(v => v.Player != this))
				{
					var d = AttackScore(u, v, terrain);
					if (u.InRange(v) && d > damage && d >= 10)
					{
						foe = v;
						go = null;
						damage = d;
					}
					else
					{
						var ext = u.InExtandedRange(v, terrain, allUnits);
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
					u.Attack(foe, terrain);
					if (foe.Life <= 0)
						allUnits.Remove(foe);
					if (u.Life <= 0)
					{
						allUnits.Remove(u);
						--i;
					}
					continue;
				}

				// Heal itself if possible and necessary
				if (u.Life <= 90)
				{
					// If already on a friendly building, don't move
					var under = allBuildings[(int)u.Position.Y, (int)u.Position.X];
					if (under != null && under.Player == this)
					{
						u.Defend();
						continue;
					}

					// Search for ally building in range
					Vector2? hPos = null;
					for (var y = 0; y < allBuildings.GetLength(0); ++y)
						for (var x = 0; x < allBuildings.GetLength(1); ++x)
							if (allBuildings[y, x] != null
								&& allBuildings[y, x].Player == this
								&& u.CanMove(new Vector2(x, y), terrain, allUnits))
							{
								var pf = new AStar(terrain, allUnits, u);
								var nodes = pf.FindPath(new Point((int)u.Position.X, (int)u.Position.Y), new Point(x, y));
								if (nodes != null && nodes.Any() && nodes.Last().DistanceTraveled <= u.MovingDistance)
									hPos = new Vector2(x, y);
							}
					if (hPos.HasValue)
					{
						u.Move(hPos.Value);
						u.Defend();
						continue;
					}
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
							continue;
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
							continue;
						}
					}
				}

				// In other cases stay and defend (#51)
				u.Defend();
			}
		}

		/// <summary>
		/// How much the AI wants this attack (more is better; under 10 it doesn't attack).
		/// Usually the damage done. A unit used up by attacking (the Cruise Missile) is
		/// worth the value it destroys instead (damage × the target's price), and only
		/// on a target worth at least half its own price, so it isn't wasted.
		/// </summary>
		internal static int AttackScore(Unit attacker, Unit target, Terrain[,] terrain)
		{
			var damage = attacker.Damage(target, terrain);
			if (!attacker.Definition.DestroyedAfterAttacking)
				return damage;
			if (target.Price * 2 < attacker.Price)
				return 0;
			return Math.Min(damage, target.Life) * target.Price / 100;
		}
	}
}