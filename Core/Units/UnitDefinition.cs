using System;
using System.Collections.Generic;
using System.Linq;
using TBS.Core.Maps;

namespace TBS.Core.Units
{
	/// <summary>
	/// What every unit of one type has in common, read once from Units.json: price,
	/// movement, weapons and so on. Each <see cref="Unit"/> adds its own state
	/// (position, life, ammo) on top.
	/// </summary>
	internal sealed class UnitDefinition
	{
		/// <summary>Unit type, such as "Infantry"; also the key in Units.json.</summary>
		internal string Name { get; init; }
		internal int Price { get; init; }
		internal int Gas { get; init; }
		/// <summary>Gas the unit uses each day while on the map, on top of what moving uses (#151); 0 for most units.</summary>
		internal int GasPerDay { get; init; }
		internal MoveType MovementType { get; init; }
		internal int MovementDistance { get; init; }
		internal UnitType UnitType { get; init; }
		internal int Vision { get; init; }
		internal Weapon MainWeapon { get; init; }
		internal Weapon SecondaryWeapon { get; init; }
		/// <summary>Main weapon ammunition a new unit starts with; -1 when it has none.</summary>
		internal int Ammo { get; init; }
		internal int AttackRangeMin { get; init; }
		internal int AttackRangeMax { get; init; }
		internal bool CanCapture { get; init; }
		/// <summary>Type of building that produces this unit, or null when none does.</summary>
		internal BuildingType? Building { get; init; }

		/// <summary>Room the unit takes up aboard a carrier.</summary>
		internal int CarrySize { get; init; } = 1;

		/// <summary>Room for carried units: the sum of their <see cref="CarrySize"/>s. 0 when it carries nothing.</summary>
		internal int CarryCapacity { get; init; }

		/// <summary>Unit types this unit can carry; empty when it carries nothing.</summary>
		internal IReadOnlyList<string> CanCarry { get; init; } = Array.Empty<string>();

		/// <summary>Whether the unit is destroyed once it has attacked, like the Cruise Missile (#52).</summary>
		internal bool DestroyedAfterAttacking { get; init; }

		/// <summary>
		/// Whether any attack by an armed unit destroys it outright, whatever the damage
		/// chart says, without a counter-attack, like the Cruise Missile (#52).
		/// </summary>
		internal bool DestroyedWhenAttacked { get; init; }

		/// <summary>
		/// Whether the unit resupplies its player's units next to it, like the Rig (#109);
		/// see <see cref="Unit.ResupplyOthers"/>.
		/// </summary>
		internal bool ResuppliesAdjacent { get; init; }

		/// <summary>Whether units of this type can carry units of another type.</summary>
		internal bool CanCarryType(string type) => CanCarry.Contains(type);

		/// <summary>Whether units of this type can be on a terrain at all.</summary>
		internal bool CanStandOn(Terrain terrain) => terrain.MoveCosts[MovementType] >= 0;

		/// <summary>
		/// What entering a terrain costs units of this type, at most their whole move
		/// (so one tile is always within a turn); negative when they can't enter it.
		/// </summary>
		internal int WeightOn(Terrain terrain) => Math.Min(terrain.MoveCosts[MovementType], MovementDistance);
	}
}
