using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using TBS.Core.Maps;

namespace TBS.Core.Units
{
	/// <summary>
	/// What every unit of one type has in common, read once from Units.xml: price,
	/// movement, weapons and so on. Each <see cref="Unit"/> adds its own state
	/// (position, life, ammo) on top.
	/// </summary>
	internal sealed class UnitDefinition
	{
		/// <summary>Unit type, such as "Infantry"; also the key in Units.xml.</summary>
		internal string Name { get; init; }
		internal int Price { get; init; }
		internal int Gas { get; init; }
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

		/// <summary>Whether units of this type can carry units of another type.</summary>
		internal bool CanCarryType(string type) => CanCarry.Contains(type);

		/// <summary>Reads one &lt;Unit&gt; element of Units.xml.</summary>
		/// <exception cref="InvalidDataException">An attribute is missing or has a value that can't be read.</exception>
		internal static UnitDefinition FromXml(XElement element)
		{
			var name = Required(element, "Name", "?");
			var definition = new UnitDefinition
			{
				Name = name,
				Price = Int(element, "Price", name),
				Gas = Int(element, "Gas", name),
				MovementType = Enum<MoveType>(element, "MovementType", name),
				MovementDistance = Int(element, "MovementDistance", name),
				UnitType = Enum<UnitType>(element, "UnitType", name),
				Vision = Int(element, "Vision", name),
				MainWeapon = WeaponOf(element, "MainWeapon", name),
				SecondaryWeapon = WeaponOf(element, "SecondaryWeapon", name),
				Ammo = Int(element, "Ammo", name),
				AttackRangeMin = Int(element, "AttackRangeMin", name),
				AttackRangeMax = Int(element, "AttackRangeMax", name),
				CanCapture = Bool(element, "CanCapture", name),
				Building = BuildingOf(element, name),
				CarrySize = OptionalInt(element, "CarrySize", name, 1, 1),
				CarryCapacity = OptionalInt(element, "CarryCapacity", name, 0, 0),
				CanCarry = (element.Attribute("CanCarry")?.Value ?? "")
					.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
				DestroyedAfterAttacking = OptionalBool(element, "DestroyedAfterAttacking", name),
				DestroyedWhenAttacked = OptionalBool(element, "DestroyedWhenAttacked", name),
			};
			if ((definition.CarryCapacity > 0) != (definition.CanCarry.Count > 0))
				throw new InvalidDataException($"Units.xml: unit '{name}' needs both a CarryCapacity and CanCarry, or neither.");
			// Ammo counts main weapon shots, so without a main weapon it means nothing.
			if (definition.MainWeapon == Weapon.None && definition.Ammo >= 0)
				throw new InvalidDataException($"Units.xml: unit '{name}' has Ammo but no MainWeapon; use Ammo=\"-1\".");
			return definition;
		}

		/// <summary>A true/false attribute that may be left out (false).</summary>
		private static bool OptionalBool(XElement element, string attribute, string unit) =>
			element.Attribute(attribute) != null && Bool(element, attribute, unit);

		/// <summary>An attribute that may be left out, with its default and smallest allowed value.</summary>
		private static int OptionalInt(XElement element, string attribute, string unit, int defaultValue, int minimum)
		{
			if (element.Attribute(attribute) == null)
				return defaultValue;
			var value = Int(element, attribute, unit);
			if (value < minimum)
				throw Invalid(attribute, unit, value.ToString());
			return value;
		}

		private static string Required(XElement element, string attribute, string unit)
		{
			var value = element.Attribute(attribute)?.Value;
			if (value == null)
				throw new InvalidDataException($"Units.xml: unit '{unit}' has no {attribute}.");
			return value;
		}

		private static int Int(XElement element, string attribute, string unit)
		{
			var value = Required(element, attribute, unit);
			if (!int.TryParse(value, out var result))
				throw Invalid(attribute, unit, value);
			return result;
		}

		private static bool Bool(XElement element, string attribute, string unit)
		{
			var value = Required(element, attribute, unit);
			if (!bool.TryParse(value, out var result))
				throw Invalid(attribute, unit, value);
			return result;
		}

		private static T Enum<T>(XElement element, string attribute, string unit)
			where T : struct, Enum
		{
			var value = Required(element, attribute, unit);
			if (!System.Enum.TryParse<T>(value, true, out var result) || !System.Enum.IsDefined(result))
				throw Invalid(attribute, unit, value);
			return result;
		}

		private static Weapon WeaponOf(XElement element, string attribute, string unit) =>
			Required(element, attribute, unit) == "" ? Weapon.None : Enum<Weapon>(element, attribute, unit);

		/// <summary>The building type, or null for a name starting with "!": "!Carrier" is a unit, so no building makes it.</summary>
		private static BuildingType? BuildingOf(XElement element, string unit) =>
			Required(element, "Building", unit).StartsWith('!') ? null : Enum<BuildingType>(element, "Building", unit);

		private static InvalidDataException Invalid(string attribute, string unit, string value) =>
			new InvalidDataException($"Units.xml: unit '{unit}' has an invalid {attribute} \"{value}\".");
	}
}
