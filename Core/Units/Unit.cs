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

		/// <summary>
		/// The unit's rank as a veteran (#210): one for each enemy it destroyed, from 0 up to
		/// the catalogue's <see cref="Ranks.Highest"/>.
		/// </summary>
		internal int Rank { get; private set; }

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
		/// <exception cref="ArgumentOutOfRangeException">The rank is below 0 or above the catalogue's highest.</exception>
		internal void Restore(int life, int ammo, int gas, bool moved, bool defending, int rank = 0)
		{
			if (rank < 0 || rank > Catalog.Ranks.Highest)
				throw new ArgumentOutOfRangeException(nameof(rank), rank, $"Ranks go from 0 to {Catalog.Ranks.Highest}.");
			Rank = rank;
			Life = life;
			Ammo = ammo;
			Gas = gas;
			Moved = moved;
			Defending = defending;
		}

		/// <summary>
		/// Puts the unit back as it was earlier in the turn (#224), at the end of its player's
		/// list, which <see cref="Players.Player.Restore"/> has emptied. The units aboard come
		/// back with <see cref="RestoreAboard"/>.
		/// </summary>
		internal void Restore(UnitState state)
		{
			Position = state.Position;
			Restore(state.Life, state.Ammo, state.Gas, state.Moved, state.Defending, state.Rank);
			Carrier = state.Carrier;
			_cargo.Clear();
			Player.Units.Add(this);
		}

		/// <summary>Puts the unit back aboard its <see cref="Carrier"/>, once every unit has been restored (#224).</summary>
		internal void RestoreAboard() => Carrier._cargo.Add(this);

		/// <summary>
		/// How far the unit can move this turn (#151): its movement, or less when it has
		/// less gas left, since moving uses as much gas as the move costs.
		/// </summary>
		internal int MoveBudget => Math.Min(MovingDistance, Gas);

		/// <summary>
		/// Moves the unit to a tile it can reach this turn, using the gas the cheapest route
		/// there costs (#151). Does nothing if the unit has already moved.
		/// </summary>
		/// <param name="position">The tile; the unit's own tile costs nothing.</param>
		/// <param name="battlefield">The map the unit is on.</param>
		internal void MoveTo(Point position, Battlefield battlefield)
		{
			if (!Moved)
				Move(position, GasTo(position, new MovementRange(battlefield, this, MoveBudget)));
		}

		/// <summary>
		/// The gas a move to a tile uses: what the cheapest route there costs (#151), the
		/// cost <paramref name="reach"/> found.
		/// </summary>
		/// <param name="position">The tile.</param>
		/// <param name="reach">Where this unit can get to from where it stands, within <see cref="MoveBudget"/>.</param>
		/// <exception cref="InvalidOperationException">The unit can't reach the tile this turn.</exception>
		internal int GasTo(Point position, MovementRange reach)
		{
			if (reach.Start != Position || !reach.TryGetCost(position, out var cost))
				throw new InvalidOperationException($"{Type} at ({Position.X}, {Position.Y}) can't reach ({position.X}, {position.Y}) this turn.");
			return cost;
		}

		/// <summary>
		/// Moves the unit, which then has <paramref name="gasUsed"/> less gas (#151) and is
		/// done moving for the turn. Does nothing if it has already moved.
		/// </summary>
		/// <param name="position">The tile to move to.</param>
		/// <param name="gasUsed">The gas the move costs, from 0 to <see cref="Gas"/>; see <see cref="GasTo"/>.</param>
		internal void Move(Point position, int gasUsed)
		{
			if (Moved)
				return;
			if (gasUsed < 0 || gasUsed > Gas)
				throw new ArgumentOutOfRangeException(nameof(gasUsed), gasUsed, $"{Type} has {Gas} gas.");
			Gas -= gasUsed;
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
		/// <see cref="Battlefield.Board"/> takes care of, and is done for the turn.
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

		internal bool CanMove(Point position, Battlefield battlefield)
		{
			return battlefield.Contains(position)
				&& Definition.CanStandOn(battlefield.TerrainAt(position))
				&& battlefield.UnitAt(position) == null;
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
		/// Whether this unit, defending, fires at an attacker on a tile before the attacker's
		/// own shot lands: it must be able to fire and reach that tile. A unit destroyed
		/// by any attack never fires back.
		/// </summary>
		private bool FiresFirstAt(Unit attacker, Point attackerTile) =>
			Defending && Life > 0 && !Definition.DestroyedWhenAttacked && CanFire && InRange(Position, attackerTile);

		/// <summary>
		/// Defence stars the unit gets where it stands (#85): its building's, or else its
		/// terrain's. Air units fly above it and get none.
		/// </summary>
		internal int DefenseStars(Battlefield battlefield) =>
			DefenseStars(Position, battlefield);

		/// <summary>The defence stars the unit would get on another tile.</summary>
		private int DefenseStars(Point tile, Battlefield battlefield)
		{
			if (MovementType == MoveType.Air)
				return 0;
			return battlefield.BuildingAt(tile)?.Defense ?? battlefield.TerrainAt(tile).Defense;
		}

		/// <summary>
		/// Damage this unit does with a base damage (as in Advance Wars), scaled by its
		/// shown life, then cut by 10% of the target's shown life per defence star
		/// (#85); then raised by this unit's rank and cut by the target's (#210); and cut
		/// by <see cref="DefendingDamage"/> when the target is defending.
		/// </summary>
		private int Hit(int baseDamage, int life, Unit target, int targetLife, int targetStars)
		{
			var attack = Catalog.Ranks.Bonus(Rank).Attack;
			var defense = target.Catalog.Ranks.Bonus(target.Rank).Defense;
			// Whole numbers multiplied first, so that rank 0 divides exactly as before.
			var damage = (long)baseDamage * ToShownLife(life) * (100 - targetStars * ToShownLife(targetLife))
				* (100 + attack) * (100 - defense);
			return (int)(damage / 10_000_000.0 * (target.Defending ? DefendingDamage : 1));
		}

		/// <summary>
		/// The life one shot at another unit takes off, when the two have the given life:
		/// the rule behind <see cref="Damage"/> and <see cref="Resolve"/>.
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
			return Definition.WeightOn(terrain);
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
		/// <param name="battlefield">The map both units are on.</param>
		internal int Damage(Unit other, Battlefield battlefield) =>
			Shot(Life, other, other.Life, other.DefenseStars(battlefield));

		/// <summary>
		/// What <see cref="Attack"/> would do to both units if this one attacked from a tile,
		/// without changing either of them (#94).
		/// </summary>
		/// <param name="other">The target.</param>
		/// <param name="from">The tile to attack from; this unit may still have to move there.</param>
		/// <param name="battlefield">The map both units are on.</param>
		internal AttackForecast Forecast(Unit other, Point from, Battlefield battlefield)
		{
			if (!InRange(from, other.Position))
				return new AttackForecast(0, 0);

			var exchange = Resolve(other, from, battlefield);
			return new AttackForecast(other.Life - exchange.TargetLife, Life - exchange.AttackerLife);
		}

		/// <summary>
		/// Works out a fight without changing either unit (#182), the one rule behind
		/// <see cref="Forecast"/> and <see cref="Attack"/>: a defending target that can reach
		/// the attacker fires first (#51) and not again; then the attacker fires if it is still
		/// alive; a unit its own attack destroys is gone; otherwise a target that survives,
		/// can be hurt and can reach the attacker fires back.
		/// </summary>
		/// <param name="other">The target, in range of <paramref name="from"/>.</param>
		/// <param name="from">The tile the attack is made from.</param>
		/// <param name="battlefield">The map both units are on.</param>
		private Exchange Resolve(Unit other, Point from, Battlefield battlefield)
		{
			var life = Life;
			var otherLife = other.Life;
			var usedAmmo = false;
			var otherUsedAmmo = false;
			void OtherFires()
			{
				life = Math.Max(0, life - other.Shot(otherLife, this, life, DefenseStars(from, battlefield)));
				otherUsedAmmo = other.UsesAmmoOn(this);
			}

			var preempted = other.FiresFirstAt(this, from);
			if (preempted)
				OtherFires();
			if (life > 0)
			{
				otherLife = Math.Max(0, otherLife - Shot(life, other, otherLife, other.DefenseStars(battlefield)));
				usedAmmo = UsesAmmoOn(other);
				if (Definition.DestroyedAfterAttacking)
					life = 0;
				else if (!preempted && otherLife > 0 && !other.Definition.DestroyedWhenAttacked
					&& other.InRange(other.Position, from))
					OtherFires();
			}
			return new Exchange(life, otherLife, usedAmmo, otherUsedAmmo);
		}

		/// <summary>
		/// Whether a shot at <paramref name="other"/> uses ammo: it can be hurt, by the main
		/// weapon. A unit destroyed when attacked takes no ammo to destroy.
		/// </summary>
		private bool UsesAmmoOn(Unit other) =>
			CanHurt(other) && !other.Definition.DestroyedWhenAttacked && ChooseWeapon(other).Main;

		/// <summary>
		/// The weapon this unit fires at <paramref name="other"/>: the main one while it has
		/// ammo and can hurt the target, else the secondary one. Shared by
		/// <see cref="Shot"/> and <see cref="UsesAmmoOn"/>.
		/// </summary>
		/// <returns>Whether it is the main weapon (which uses ammo), and its base damage from the chart.</returns>
		private (bool Main, int BaseDamage) ChooseWeapon(Unit other)
		{
			var dmg = Catalog.Damage(this, other);
			if (MainWeapon != Weapon.None && Ammo > 0 && dmg.Item1 > 0)
				return (true, dmg.Item1);
			return (false, dmg.Item2);
		}

		/// <summary>
		/// This unit attacks another from where it stands, as <see cref="Resolve"/> works it
		/// out: both lose life (never below 0), whoever fired its main weapon uses one ammo,
		/// whoever is destroyed dies, and the one that destroyed it gains a rank (#210).
		/// Nothing happens if the target is out of range or this unit is already destroyed.
		/// </summary>
		/// <param name="other">The target.</param>
		/// <param name="battlefield">The map both units are on.</param>
		internal void Attack(Unit other, Battlefield battlefield)
		{
			if (!InRange(other) || Life <= 0)
				return;

			var exchange = Resolve(other, Position, battlefield);
			Life = exchange.AttackerLife;
			other.Life = exchange.TargetLife;
			if (exchange.AttackerUsedAmmo)
				Ammo--;
			if (exchange.TargetUsedAmmo)
				other.Ammo--;
			if (other.Life <= 0)
				other.Die();
			if (Life <= 0)
				Die();

			// Only one of the two can destroy the other, since a destroyed unit never fires.
			// A Cruise Missile, gone once it hits, gains nothing.
			if (other.Life <= 0 && Life > 0)
				RankUp();
			else if (Life <= 0 && other.Life > 0)
				other.RankUp();
		}

		/// <summary>Gains a rank for destroying an enemy (#210), unless it has the highest already.</summary>
		private void RankUp() => Rank = Math.Min(Rank + 1, Catalog.Ranks.Highest);

		/// <summary>How far, in tiles, units can be dropped from their carrier; a diagonal step counts as one.</summary>
		internal const int DropDistance = 2;

		/// <summary>
		/// Where the units aboard would land if this carrier dropped them from a tile:
		/// each, in boarding order, on the nearest free tile it can stand on within
		/// <see cref="DropDistance"/> (then top to bottom, left to right). Units with
		/// no such tile are left out and stay aboard.
		/// </summary>
		/// <param name="from">The tile the carrier drops from; the carrier counts as having left its current tile.</param>
		/// <param name="battlefield">The map the carrier is on.</param>
		internal IReadOnlyList<(Unit Unit, Point Tile)> PlanDrop(Point from, Battlefield battlefield)
		{
			var taken = new HashSet<Point>(battlefield.Units.Where(u => u != this).Select(u => u.Position)) { from };
			var ordered = TilesInDropReach(from, battlefield).ToList();

			var plan = new List<(Unit, Point)>();
			foreach (var u in _cargo)
			{
				foreach (var tile in ordered)
				{
					if (taken.Contains(tile) || !u.Definition.CanStandOn(battlefield.TerrainAt(tile)))
						continue;
					taken.Add(tile);
					plan.Add((u, tile));
					break;
				}
			}
			return plan;
		}

		/// <summary>
		/// The tiles on the map within <see cref="DropDistance"/> of a tile, in the order drops
		/// use them: the nearest first, then top to bottom, left to right. Not the tile itself.
		/// </summary>
		internal static IEnumerable<Point> TilesInDropReach(Point from, Battlefield battlefield)
		{
			for (var distance = 1; distance <= DropDistance; ++distance)
				for (var dy = -distance; dy <= distance; ++dy)
					for (var dx = -distance; dx <= distance; ++dx)
					{
						var tile = new Point(from.X + dx, from.Y + dy);
						if (TileDistance.Around(tile, from) == distance && battlefield.Contains(tile))
							yield return tile;
					}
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
		/// Joins another unit (see <see cref="CanMergeInto"/>) and leaves the game;
		/// <see cref="Battlefield.Merge"/> takes it off the map. The other unit gets the two units' life, up to
		/// full, their ammo and gas added up, and the higher of their ranks (#210); it is
		/// done for the turn. Life over full is refunded to the player at the unit's price
		/// per 100 life points.
		/// </summary>
		/// <returns>The money refunded.</returns>
		internal int MergeInto(Unit other)
		{
			if (!CanMergeInto(other))
				throw new InvalidOperationException($"{Type} can't merge into {other.Type}.");

			var life = Life + other.Life;
			other.Life = Math.Min(life, MaxLife);
			var refund = PriceOf(Math.Max(life - MaxLife, 0));

			// Added up even past the starting amounts, stopping at int.MaxValue instead of
			// wrapping round. A weapon without ammo (-1) stays without.
			if (Definition.Ammo >= 0)
				other.Ammo = AddWithoutOverflow(other.Ammo, Ammo);
			other.Gas = AddWithoutOverflow(other.Gas, Gas);
			other.Rank = Math.Max(other.Rank, Rank);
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

		/// <summary>Life a repair adds at most: 2 shown points a day, as in Advance Wars.</summary>
		internal const int RepairLife = 20;

		/// <summary>
		/// What life points of this unit are worth (#208): its price per 100 life points, the
		/// rate for both repairs and the refund when merging.
		/// </summary>
		private int PriceOf(int life) => life * Price / MaxLife;

		/// <summary>
		/// Repairs the unit on a building that services it, at the start of its player's turn
		/// (#208), paid by its player at <see cref="PriceOf"/>: <see cref="RepairLife"/>
		/// life up to full, else half that if that is all the player can pay, else nothing.
		/// </summary>
		/// <returns>The money it cost.</returns>
		internal int Repair()
		{
			foreach (var life in new[] { RepairLife, RepairLife / 2 })
			{
				var healed = Math.Min(life, MaxLife - Life);
				var cost = PriceOf(healed);
				if (cost <= Player.Money)
				{
					Life += healed;
					Player.Money -= cost;
					return cost;
				}
			}
			return 0;
		}

		/// <summary>
		/// Whether a building heals and resupplies this unit at the start of its player's
		/// turn: one its player owns, of the type that produces the unit. Units from a
		/// factory can use any building, and planes no building makes (the Seaplane) use
		/// Airports, since they would crash without gas (#151).
		/// </summary>
		internal bool IsServicedBy(Building building) =>
			building != null && building.Player == Player
			&& (building.Type == (Building ?? ServicingBuildingWhenNoneMakesIt)
				|| Building == BuildingType.Factory);

		/// <summary>Where a unit no building makes gets serviced: an Airport for planes, nowhere for the others.</summary>
		private BuildingType? ServicingBuildingWhenNoneMakesIt =>
			UType == UnitType.Air ? BuildingType.Airport : null;

		/// <summary>
		/// Uses the gas the unit needs each day (#151), down to none: the start of its player's
		/// turn calls it for the units on the map, never for those aboard a carrier.
		/// </summary>
		internal void UseDailyGas()
		{
			Gas = Math.Max(0, Gas - Definition.GasPerDay);
		}

		/// <summary>
		/// Whether the unit crashes at the start of its player's turn (#151): a plane on the
		/// map with no gas left. Copters and every other unit are only stranded: they can't
		/// move until they are resupplied, but can still fight.
		/// </summary>
		internal bool Crashes => UType == UnitType.Air && Gas == 0 && Carrier == null;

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
			TileDistance.Steps(Position, other.Position) == 1;

		/// <summary>
		/// Checks if an unit is in immediate range, meaning that no move is required to attack.
		/// </summary>
		/// <param name="other">Unit to check whether in direct range or not.</param>
		/// <returns>Whether the other unit is in direct range or not.</returns>
		internal bool InRange(Unit other) => InRange(Position, other.Position);

		/// <summary>Whether the unit, standing on one tile, has another tile in its attack range.</summary>
		private bool InRange(Point from, Point target)
		{
			var diff = TileDistance.Steps(from, target);
			return diff >= RangeMin && diff <= RangeMax;
		}

		/// <summary>
		/// Where the unit can attack another from this turn: where it stands, or (for units
		/// that can move and attack) a tile it can move to.
		/// </summary>
		/// <param name="other">The unit to attack.</param>
		/// <param name="battlefield">The map both units are on.</param>
		/// <returns>The tile to attack from, or null if the other unit is out of reach.</returns>
		internal Point? InExtandedRange(Unit other, Battlefield battlefield)
		{
			return InExtandedRange(other, new MovementRange(battlefield, this, MoveBudget));
		}

		/// <summary>
		/// Same as <see cref="InExtandedRange(Unit, Battlefield)"/>, with this
		/// unit's reach (a budget of <see cref="MoveBudget"/>) worked out once, so
		/// checking every enemy doesn't search the map again (#12).
		/// </summary>
		internal Point? InExtandedRange(Unit other, MovementRange reach)
		{
			var target = other.Position;

			// Row by row, so the first tile found is the one the AI has always picked.
			for (var y = reach.Start.Y - MoveBudget; y <= reach.Start.Y + MoveBudget; ++y)
				for (var x = reach.Start.X - MoveBudget; x <= reach.Start.X + MoveBudget; ++x)
				{
					var tile = new Point(x, y);
					if (tile != reach.Start && !CanMoveToAttackFrom(tile, reach))
						continue;
					var distance = TileDistance.Steps(target, tile);
					if (distance >= RangeMin && distance <= RangeMax)
						return tile;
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
