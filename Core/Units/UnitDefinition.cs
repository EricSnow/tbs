using System;
using System.IO;
using System.Xml.Linq;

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
		/// <summary>Type of building that produces this unit, such as "Factory".</summary>
		internal string Building { get; init; }

		/// <summary>Reads one &lt;Unit&gt; element of Units.xml.</summary>
		/// <exception cref="InvalidDataException">An attribute is missing or has a value that can't be read.</exception>
		internal static UnitDefinition FromXml(XElement element)
		{
			var name = Required(element, "Name", "?");
			return new UnitDefinition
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
				Building = Required(element, "Building", name),
			};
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

		private static InvalidDataException Invalid(string attribute, string unit, string value) =>
			new InvalidDataException($"Units.xml: unit '{unit}' has an invalid {attribute} \"{value}\".");
	}
}
