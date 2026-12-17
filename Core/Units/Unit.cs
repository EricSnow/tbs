using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Players;

namespace TBS.Core.Units
{
	/// <summary>A unit on the map, belonging to a player. Create them with <see cref="UnitCatalog.Create"/>.</summary>
	public class Unit
	{
		/// <summary>The unit types this unit was created from; its damage chart decides how hard it hits.</summary>
		internal UnitCatalog Catalog { get; }
		/// <summary>What all units of this type have in common.</summary>
		internal UnitDefinition Definition { get; }
		/// <summary>Unit type, such as "Infantry" or "Tank".</summary>
		public string Type => Definition.Name;
		internal int MovingDistance => Definition.MovementDistance;
		internal int VisionDistance => Definition.Vision;
		/// <summary>Tile position (x, y).</summary>
		public Point Position { get; private set; }
		/// <summary>The player the unit belongs to.</summary>
		public Player Player { get; private set; }
		/// <summary>Whether the unit has finished its move this turn.</summary>
		public bool Moved { get; set; }
		/// <summary>Whether the unit can capture buildings.</summary>
		public bool CanCapture => Definition.CanCapture;
		internal int Price => Definition.Price;
		internal int Ammo { get; private set; }
		internal int RangeMin => Definition.AttackRangeMin;
		internal int RangeMax => Definition.AttackRangeMax;
		internal int Gas { get; private set; }
		/// <summary>Health from 1 to 100; shown as tenths, rounded up.</summary>
		public int Life { get; set; }
		internal MoveType MovementType => Definition.MovementType;
		internal UnitType UType => Definition.UnitType;
		internal Weapon MainWeapon => Definition.MainWeapon;
		internal Weapon SecondaryWeapon => Definition.SecondaryWeapon;
		/// <summary>Type of building that produces this unit, or null when none does.</summary>
		public BuildingType? Building => Definition.Building;

		private readonly List<Unit> _cargo = new List<Unit>();

		/// <summary>Units aboard, in the order they boarded. They are not on the map until dropped.</summary>
		public IReadOnlyList<Unit> Cargo => _cargo;

		/// <summary>The unit carrying this one, or null when it is on the map.</summary>
		internal Unit Carrier { get; private set; }

		/// <summary>Room left aboard: the capacity minus the sizes of the units aboard.</summary>
		internal int FreeRoom => Definition.CarryCapacity - _cargo.Sum(u => u.Definition.CarrySize);

		/// <summary>Creates a full-health unit of a type for a player, who gets it in <see cref="Player.Units"/>.</summary>
		internal Unit(UnitCatalog catalog, UnitDefinition definition, Player player, Point position)
		{
			Catalog = catalog;
			Definition = definition;
			Position = position;
			Player = player;
			Player.Units.Add(this);
			Ammo = definition.Ammo;
			Gas = definition.Gas;
			Life = 100;
		}

		/// <summary>
		/// Puts the unit back as it was in a saved game (#95). Units aboard a carrier board
		/// it first, since <see cref="Board"/> ends their turn.
		/// </summary>
		internal void Restore(int life, int ammo, int gas, bool moved, bool defending)
		{
			Life = life;
			Ammo = ammo;
			Gas = gas;
			Moved = moved;
			Defending = defending;
		}

		internal void Move(Point position)
		{
			if (Moved)
				return;
			Position = position;
			foreach (var u in _cargo)
				u.Position = position;
			Moved = true;
		}

		/// <summary>Whether this unit can board a carrier, and if not, why.</summary>
		internal BoardCheck CanBoard(Unit carrier)
		{
			if (carrier == this || carrier.Player != Player || !carrier.Definition.CanCarryType(Type))
				return BoardCheck.NotCarried;
			if (_cargo.Count > 0)
				return BoardCheck.NotEmpty;
			if (carrier.FreeRoom < Definition.CarrySize)
				return BoardCheck.NoRoom;
			return BoardCheck.Allowed;
		}

		/// <summary>
		/// Boards a carrier (see <see cref="CanBoard"/>): the unit leaves the map, which
		/// the caller takes care of, and is done for the turn.
		/// </summary>
		internal void Board(Unit carrier)
		{
			if (CanBoard(carrier) != BoardCheck.Allowed)
				throw new InvalidOperationException($"{Type} can't board {carrier.Type}.");
			Position = carrier.Position;
			Moved = true;
			Carrier = carrier;
			carrier._cargo.Add(this);
		}

		/// <summary>
		/// Starts a map aboard a carrier (see <see cref="CanBoard"/>): like <see cref="Board"/>,
		/// but the unit is not done for the turn, like every unit when a map starts.
		/// </summary>
		internal void BoardAtStart(Unit carrier)
		{
			Board(carrier);
			Moved = false;
		}

		internal bool CanMove(Point position, Terrain[,] terrain, List<Unit> allUnits)
		{
			return !(position.X < 0 || position.Y < 0
				|| position.X >= terrain.GetLength(1) || position.Y >= terrain.GetLength(0)
				|| terrain[position.Y, position.X].MoveCosts[MovementType] < 0
				|| allUnits.Any(u => u.Position == position));
		}

		/// <summary>
		/// Whether the unit is defending (#51): attacks on it do
		/// <see cref="DefendingDamage"/> of their damage, and it fires first at attackers
		/// it can hit. Lasts until its player's next turn starts.
		/// </summary>
		public bool Defending { get; internal set; }

		/// <summary>The share of damage a defending unit takes: 10% less.</summary>
		internal const double DefendingDamage = 0.9;

		/// <summary>Ends the unit's turn where it is, defending (#51). Call after any move.</summary>
		internal void Defend()
		{
			Moved = true;
			Defending = true;
		}

		/// <summary>
		/// Whether this unit, defending, fires at an attacker before the attacker's own
		/// shot lands: it must be able to fire and reach the attacker. A unit destroyed
		/// by any attack never fires back.
		/// </summary>
		internal bool FiresFirstAt(Unit attacker) =>
			FiresFirstAt(attacker, attacker.Position);

		/// <summary>Same as <see cref="FiresFirstAt(Unit)"/>, for an attacker on another tile.</summary>
		private bool FiresFirstAt(Unit attacker, Point attackerTile) =>
			Defending && Life > 0 && !Definition.DestroyedWhenAttacked && CanFire && InRange(Position, attackerTile);

		/// <summary>
		/// Defence stars the unit gets where it stands (#85): its building's, or else its
		/// terrain's. Air units fly above it and get none.
		/// </summary>
		/// <param name="terrain">The map, indexed [y, x].</param>
		/// <param name="buildings">The buildings, indexed [y, x]; null where there are none.</param>
		internal int DefenseStars(Terrain[,] terrain, Building[,] buildings) =>
			DefenseStars(Position, terrain, buildings);

		/// <summary>The defence stars the unit would get on another tile.</summary>
		private int DefenseStars(Point tile, Terrain[,] terrain, Building[,] buildings)
		{
			if (MovementType == MoveType.Air)
				return 0;
			return buildings[tile.Y, tile.X]?.Defense ?? terrain[tile.Y, tile.X].Defense;
		}

		/// <summary>
		/// Damage done by a base damage (as in Advance Wars), scaled by the attacker's
		/// shown life, then cut by 10% of the target's shown life per defence star
		/// (#85), and by <see cref="DefendingDamage"/> when the target is defending.
		/// </summary>
		private static int Hit(int baseDamage, int life, Unit target, int targetLife, int targetStars) =>
			(int)(baseDamage * ToShownLife(life) * (100 - targetStars * ToShownLife(targetLife)) / 1000.0
				  * (target.Defending ? DefendingDamage : 1));

		/// <summary>
		/// The life one shot at another unit takes off, when the two have the given life:
		/// the rule behind <see cref="Damage"/> and <see cref="Forecast"/>. <see cref="Attack"/> hits the same way.
		/// </summary>
		private int Shot(int life, Unit other, int otherLife, int otherStars)
		{
			if (!CanHurt(other))
				return 0;
			if (other.Definition.DestroyedWhenAttacked)
				return otherLife;
			return Hit(ChooseWeapon(other).BaseDamage, life, other, otherLife, otherStars);
		}

		/// <summary>Whether the unit attacks only adjacent tiles, and so can move and attack in one turn.</summary>
		public bool CanMoveAndAttack()
		{
			return RangeMax == RangeMin && RangeMax == 1;
		}

		internal int WeightFromType(Terrain terrain)
		{
			return Math.Min(terrain.MoveCosts[MovementType], MovingDistance);
		}

		/// <summary>Whether the unit can fire: main weapon ammo left, or a secondary weapon (which never runs out).</summary>
		internal bool CanFire => MainWeapon != Weapon.None && Ammo > 0 || SecondaryWeapon != Weapon.None;

		/// <summary>
		/// Whether an attack on another unit can do anything, wherever the two stand (#112): this
		/// unit can fire, and has a weapon that works on the target. The damage may still round
		/// down to 0 when this unit is nearly destroyed.
		/// </summary>
		internal bool CanHurt(Unit other) =>
			// Any armed unit destroys some targets, whatever the damage chart says.
			CanFire && (other.Definition.DestroyedWhenAttacked || ChooseWeapon(other).BaseDamage > 0);

		/// <summary>
		/// The damage this unit would do attacking another on the tile it stands on now,
		/// without using any ammo: the same rule as <see cref="Attack"/>, which the AI scores with.
		/// </summary>
		/// <param name="other">The target.</param>
		/// <param name="terrain">The map, indexed [y, x].</param>
		/// <param name="buildings">The buildings, indexed [y, x].</param>
		internal int Damage(Unit other, Terrain[,] terrain, Building[,] buildings) =>
			Shot(Life, other, other.Life, other.DefenseStars(terrain, buildings));

		/// <summary>
		/// What <see cref="Attack"/> would do to both units if this one attacked from a tile,
		/// without changing either of them (#94).
		/// </summary>
		/// <param name="other">The target.</param>
		/// <param name="from">The tile to attack from; this unit may still have to move there.</param>
		/// <param name="terrain">The map, indexed [y, x].</param>
		/// <param name="buildings">The buildings, indexed [y, x].</param>
		internal AttackForecast Forecast(Unit other, Point from, Terrain[,] terrain, Building[,] buildings)
		{
			if (!InRange(from, other.Position))
				return new AttackForecast(0, 0);

			var life = Life;
			var otherLife = other.Life;
			void OtherFires() =>
				life = Math.Max(0, life - other.Shot(otherLife, this, life, DefenseStars(from, terrain, buildings)));

			var preempted = other.FiresFirstAt(this, from);
			if (preempted)
				OtherFires();
			if (life > 0)
			{
				otherLife = Math.Max(0, otherLife - Shot(life, other, otherLife, other.DefenseStars(terrain, buildings)));
				if (Definition.DestroyedAfterAttacking)
					life = 0;
				else if (!preempted && otherLife > 0 && !other.Definition.DestroyedWhenAttacked
					&& other.InRange(other.Position, from))
					OtherFires();
			}
			return new AttackForecast(other.Life - otherLife, Life - life);
		}

		/// <summary>
		/// The weapon this unit fires at <paramref name="other"/>: the main one while it has
		/// ammo and can hurt the target, else the secondary one. Shared by
		/// <see cref="Shot"/> and <see cref="Attack"/> so the forecast matches the hit.
		/// </summary>
		/// <returns>Whether it is the main weapon (which uses ammo), and its base damage from the chart.</returns>
		private (bool Main, int BaseDamage) ChooseWeapon(Unit other)
		{
			var dmg = Catalog.Damage(this, other);
			if (MainWeapon != Weapon.None && Ammo > 0 && dmg.Item1 > 0)
				return (true, dmg.Item1);
			return (false, dmg.Item2);
		}

		internal void Attack(Unit other, Terrain[,] terrain, Building[,] buildings, bool counter = true)
		{
			// If the enemy is not in range or we're dead, we don't attack
			if (!InRange(other) || Life <= 0)
				return;

			// A defending target that can reach us fires first (#51), and doesn't fire again
			// afterwards; we may not survive to shoot.
			var preempted = counter && other.FiresFirstAt(this);
			if (preempted)
			{
				other.Attack(this, terrain, buildings, false);
				if (Life <= 0)
					return;
			}

			if (CanHurt(other))
			{
				if (other.Definition.DestroyedWhenAttacked)
					other.Life = 0;
				else
				{
					var (main, basedamage) = ChooseWeapon(other);
					if (main)
						Ammo--;
					other.Life -= Hit(basedamage, Life, other, other.Life, other.DefenseStars(terrain, buildings));
				}
				if (other.Life <= 0)
					other.Die();
			}

			// Only its own attack uses it up; a unit that is destroyed when attacked never fires back.
			if (Definition.DestroyedAfterAttacking && counter)
			{
				Life = 0;
				Die();
				return;
			}

			// Ennemy's counter-attack (if it's not already one)
			if (counter && !preempted && !other.Definition.DestroyedWhenAttacked)
				other.Attack(this, terrain, buildings, false);
		}

		/// <summary>How far, in tiles, units can be dropped from their carrier; a diagonal step counts as one.</summary>
		internal const int DropDistance = 2;

		/// <summary>
		/// Where the units aboard would land if this carrier dropped them from a tile:
		/// each, in boarding order, on the nearest free tile it can stand on within
		/// <see cref="DropDistance"/> (then top to bottom, left to right). Units with
		/// no such tile are left out and stay aboard.
		/// </summary>
		/// <param name="from">The tile the carrier drops from; the carrier counts as having left its current tile.</param>
		/// <param name="terrain">The map, indexed [y, x].</param>
		/// <param name="unitsOnMap">The units on the map.</param>
		internal IReadOnlyList<(Unit Unit, Point Tile)> PlanDrop(Point from, Terrain[,] terrain, IEnumerable<Unit> unitsOnMap)
		{
			var taken = new HashSet<Point>(unitsOnMap.Where(u => u != this).Select(u => u.Position)) { from };
			var tiles = new List<Point>();
			for (var dy = -DropDistance; dy <= DropDistance; ++dy)
				for (var dx = -DropDistance; dx <= DropDistance; ++dx)
				{
					var x = from.X + dx;
					var y = from.Y + dy;
					if (x >= 0 && y >= 0 && x < terrain.GetLength(1) && y < terrain.GetLength(0))
						tiles.Add(new Point(x, y));
				}
			var ordered = tiles
				.OrderBy(t => Math.Max(Math.Abs(t.X - from.X), Math.Abs(t.Y - from.Y)))
				.ThenBy(t => t.Y)
				.ThenBy(t => t.X)
				.ToList();

			var plan = new List<(Unit, Point)>();
			foreach (var u in _cargo)
			{
				foreach (var tile in ordered)
				{
					if (taken.Contains(tile) || terrain[tile.Y, tile.X].MoveCosts[u.MovementType] < 0)
						continue;
					taken.Add(tile);
					plan.Add((u, tile));
					break;
				}
			}
			return plan;
		}

		/// <summary>Leaves the carrier onto a tile (see <see cref="PlanDrop"/>); the unit is done for the turn.</summary>
		internal void DropAt(Point tile)
		{
			if (Carrier == null)
				throw new InvalidOperationException($"{Type} is not aboard a carrier.");
			Carrier._cargo.Remove(this);
			Carrier = null;
			Position = tile;
			Moved = true;
		}

		/// <summary>Full life.</summary>
		internal const int MaxLife = 100;

		/// <summary>Life as players see it, from 1 to <see cref="MaxShownLife"/>: tenths, rounded up.</summary>
		public int ShownLife => ToShownLife(Life);

		private static int ToShownLife(int life) => (int)Math.Ceiling(life / 10.0);

		/// <summary>Shown life of a unit at full life, as every unit starts.</summary>
		public const int MaxShownLife = MaxLife / 10;

		/// <summary>
		/// Whether this unit can join another (#49): a damaged unit of the same type and
		/// player, with neither of them carrying units or being carried.
		/// </summary>
		internal bool CanMergeInto(Unit other) =>
			other != this && other.Player == Player && other.Type == Type && other.Life < MaxLife
			&& _cargo.Count == 0 && other._cargo.Count == 0 && Carrier == null && other.Carrier == null;

		/// <summary>
		/// Joins another unit (see <see cref="CanMergeInto"/>) and leaves the game; the
		/// caller takes it off the map. The other unit gets the two units' life, up to
		/// full, and their ammo and gas added up; it is done for the turn. Life over
		/// full is refunded to the player at the unit's price per 100 life points.
		/// </summary>
		/// <returns>The money refunded.</returns>
		internal int MergeInto(Unit other)
		{
			if (!CanMergeInto(other))
				throw new InvalidOperationException($"{Type} can't merge into {other.Type}.");

			var life = Life + other.Life;
			other.Life = Math.Min(life, MaxLife);
			var refund = Math.Max(life - MaxLife, 0) * Price / MaxLife;

			// Added up even past the starting amounts, stopping at int.MaxValue instead of
			// wrapping round. A weapon without ammo (-1) stays without.
			if (Definition.Ammo >= 0)
				other.Ammo = AddWithoutOverflow(other.Ammo, Ammo);
			other.Gas = AddWithoutOverflow(other.Gas, Gas);
			other.Moved = true;
			other.Defending = false;

			Player.Units.Remove(this);
			Player.Money = AddWithoutOverflow(Player.Money, refund);
			return refund;
		}

		/// <summary>The sum of two non-negative amounts, at most <see cref="int.MaxValue"/>.</summary>
		internal static int AddWithoutOverflow(int a, int b) => (int)Math.Min((long)a + b, int.MaxValue);

		internal void Die()
		{
			Player.Units.Remove(this);

			// Units aboard go down with their carrier.
			foreach (var u in _cargo)
				u.Die();
			_cargo.Clear();
		}

		/// <summary>
		/// Captures a building (#77): an enemy's becomes neutral, a neutral one becomes
		/// this unit's player's. Either way, the unit is done for the turn.
		/// </summary>
		internal void Capture(Building target)
		{
			target.Capture(this);
			Moved = true;
		}

		internal void Heal(int number = 20)
		{
			Life = Math.Min(100, Life + number);
		}

		/// <summary>
		/// Whether a building heals and resupplies this unit at the start of its player's
		/// turn: one its player owns, of the type that produces the unit. Units from a
		/// factory can use any building.
		/// </summary>
		internal bool IsServicedBy(Building building) =>
			building != null && building.Player == Player
			&& (building.Type == Building || Building == BuildingType.Factory);

		/// <summary>
		/// Fills ammo and gas up to the unit type's starting amounts (#84). A merged unit
		/// may have more than that (see <see cref="MergeInto"/>), and keeps it.
		/// </summary>
		internal void Resupply()
		{
			Ammo = Math.Max(Ammo, Definition.Ammo);
			Gas = Math.Max(Gas, Definition.Gas);
		}

		/// <summary>
		/// Resupplies the units this one takes care of at the start of its player's turn
		/// (#109): those aboard it and, for a type that does so (the Rig), its player's
		/// units on the four tiles next to it. It doesn't heal them.
		/// </summary>
		/// <param name="unitsOnMap">The units on the map, of any player.</param>
		internal void ResupplyOthers(IEnumerable<Unit> unitsOnMap)
		{
			foreach (var u in _cargo)
				u.Resupply();

			if (!Definition.ResuppliesAdjacent)
				return;
			foreach (var u in unitsOnMap.Where(u => u.Player == Player && IsNextTo(u)))
				u.Resupply();
		}

		/// <summary>Whether another unit is on one of the four tiles next to this one; diagonals don't count.</summary>
		private bool IsNextTo(Unit other) =>
			Math.Abs(Position.X - other.Position.X) + Math.Abs(Position.Y - other.Position.Y) == 1;

		/// <summary>
		/// Checks if an unit is in immediate range, meaning that no move is required to attack.
		/// </summary>
		/// <param name="other">Unit to check whether in direct range or not.</param>
		/// <returns>Whether the other unit is in direct range or not.</returns>
		internal bool InRange(Unit other) => InRange(Position, other.Position);

		/// <summary>Whether the unit, standing on one tile, has another tile in its attack range.</summary>
		private bool InRange(Point from, Point target)
		{
			var diff = Math.Abs(from.Y - target.Y)
					   + Math.Abs(from.X - target.X);
			return diff >= RangeMin && diff <= RangeMax;
		}

		/// <summary>
		/// Where the unit can attack another from this turn: where it stands, or (for units
		/// that can move and attack) a tile it can move to.
		/// </summary>
		/// <param name="other">The unit to attack.</param>
		/// <param name="terrain">The map.</param>
		/// <param name="units">All units present on the map.</param>
		/// <returns>The tile to attack from, or null if the other unit is out of reach.</returns>
		internal Point? InExtandedRange(Unit other, Terrain[,] terrain, List<Unit> units)
		{
			return InExtandedRange(other, new MovementRange(terrain, units, this, MovingDistance));
		}

		/// <summary>
		/// Same as <see cref="InExtandedRange(Unit, Terrain[,], List{Unit})"/>, with this
		/// unit's reach (a budget of <see cref="MovingDistance"/>) worked out once, so
		/// checking every enemy doesn't search the map again (#12).
		/// </summary>
		internal Point? InExtandedRange(Unit other, MovementRange reach)
		{
			var target = other.Position;

			// Row by row, so the first tile found is the one the AI has always picked.
			for (var y = reach.Start.Y - MovingDistance; y <= reach.Start.Y + MovingDistance; ++y)
				for (var x = reach.Start.X - MovingDistance; x <= reach.Start.X + MovingDistance; ++x)
				{
					var tile = new Point(x, y);
					if (tile != reach.Start && !CanMoveToAttackFrom(tile, reach))
						continue;
					var distance = Math.Abs(target.X - x) + Math.Abs(target.Y - y);
					if (distance >= RangeMin && distance <= RangeMax)
						return new Point(x, y);
				}
			return null;
		}

		/// <summary>
		/// Whether the unit can move to a tile and attack from there: only units that can
		/// move and attack, and never onto another unit.
		/// </summary>
		private bool CanMoveToAttackFrom(Point tile, MovementRange reach)
		{
			return CanMoveAndAttack() && reach.CanStopOn(tile);
		}
	}
}
