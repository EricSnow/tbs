using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using TBS.Core.IO;
using TBS.Core.Maps;

namespace TBS.Core.Units
{
	/// <summary>
	/// Reads the unit definitions from Units.json (#100). The format is described in
	/// the file's header comment.
	/// </summary>
	internal sealed class UnitDefinitionReader
	{
		private const string FileName = "Units.json";

		private static readonly string[] Names =
		{
			"price", "gas", "movementType", "movementDistance", "unitType", "vision", "mainWeapon", "secondaryWeapon", "ammo",
			"attackRangeMin", "attackRangeMax", "canCapture", "building", "carrySize", "carryCapacity", "canCarry",
			"destroyedAfterAttacking", "destroyedWhenAttacked", "resuppliesAdjacent", "gasPerDay",
		};

		/// <summary>The unit, for the messages: "Units.json: unit 'Mech'".</summary>
		private readonly string _where;
		private readonly Dictionary<string, JsonElement> _properties;

		private UnitDefinitionReader(string unit, JsonElement element)
		{
			_where = $"{FileName}: unit '{unit}'";
			_properties = new Dictionary<string, JsonElement>(JsonDataFile.Properties(element, _where, Names));
		}

		/// <summary>Reads every unit, by its name and in the file's order.</summary>
		/// <exception cref="InvalidDataException">The file isn't valid JSON, or a unit is wrong; the message says why and where.</exception>
		internal static Dictionary<string, UnitDefinition> ReadAll(string json)
		{
			var units = JsonDataFile.Read(json, FileName, root =>
				JsonDataFile.Properties(root, FileName).ToDictionary(p => p.Key, p => new UnitDefinitionReader(p.Key, p.Value).Read(p.Key)));
			foreach (var carrier in units.Values)
				foreach (var cargo in carrier.CanCarry.Where(c => !units.ContainsKey(c)))
					throw new InvalidDataException($"{FileName}: unit '{carrier.Name}' can carry '{cargo}', which is not a unit.");
			return units;
		}

		private UnitDefinition Read(string name)
		{
			var definition = new UnitDefinition
			{
				Name = name,
				Price = Number("price"),
				Gas = Number("gas"),
				GasPerDay = OptionalNumber("gasPerDay", 0, 0),
				MovementType = Choice<MoveType>("movementType"),
				MovementDistance = Number("movementDistance"),
				UnitType = Choice<UnitType>("unitType"),
				Vision = Number("vision"),
				MainWeapon = ChoiceOrNull<Weapon>("mainWeapon") ?? Weapon.None,
				SecondaryWeapon = ChoiceOrNull<Weapon>("secondaryWeapon") ?? Weapon.None,
				Ammo = Number("ammo"),
				AttackRangeMin = Number("attackRangeMin"),
				AttackRangeMax = Number("attackRangeMax"),
				CanCapture = Flag("canCapture"),
				Building = ChoiceOrNull<BuildingType>("building"),
				CarrySize = OptionalNumber("carrySize", 1, 1),
				CarryCapacity = OptionalNumber("carryCapacity", 0, 0),
				CanCarry = UnitNames("canCarry"),
				DestroyedAfterAttacking = OptionalFlag("destroyedAfterAttacking"),
				DestroyedWhenAttacked = OptionalFlag("destroyedWhenAttacked"),
				ResuppliesAdjacent = OptionalFlag("resuppliesAdjacent"),
			};
			if ((definition.CarryCapacity > 0) != (definition.CanCarry.Count > 0))
				throw new InvalidDataException(_where + " needs both a \"carryCapacity\" and \"canCarry\", or neither.");
			// Ammo counts main weapon shots, so without a main weapon it means nothing.
			if (definition.MainWeapon == Weapon.None && definition.Ammo >= 0)
				throw new InvalidDataException(_where + " has \"ammo\" but no \"mainWeapon\"; use \"ammo\": -1.");
			return definition;
		}

		private JsonElement Required(string property) =>
			_properties.TryGetValue(property, out var value) ? value : throw new InvalidDataException($"{_where} has no \"{property}\".");

		private int Number(string property)
		{
			var value = Required(property);
			if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number))
				throw Invalid(property, "a whole number", value);
			return number;
		}

		/// <summary>A number that may be left out, with its default and smallest allowed value.</summary>
		private int OptionalNumber(string property, int defaultValue, int minimum)
		{
			if (!_properties.TryGetValue(property, out var value))
				return defaultValue;
			var number = Number(property);
			if (number < minimum)
				throw Invalid(property, minimum + " or more", value);
			return number;
		}

		private bool Flag(string property)
		{
			var value = Required(property);
			if (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False)
				throw Invalid(property, "true or false", value);
			return value.GetBoolean();
		}

		/// <summary>A true/false property that may be left out (false).</summary>
		private bool OptionalFlag(string property) => _properties.ContainsKey(property) && Flag(property);

		/// <summary>One of an enum's names, ignoring case. Numbers aren't names, so they are refused.</summary>
		private T Choice<T>(string property)
			where T : struct, Enum
		{
			var value = Required(property);
			var text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
			var names = Enum.GetNames<T>();
			var match = names.FirstOrDefault(n => string.Equals(n, text, StringComparison.OrdinalIgnoreCase));
			if (match == null)
				throw Invalid(property, "one of " + string.Join(", ", names), value);
			return Enum.Parse<T>(match);
		}

		/// <summary>One of an enum's names, or null for none. It can't be left out, so it isn't forgotten.</summary>
		private T? ChoiceOrNull<T>(string property)
			where T : struct, Enum =>
			Required(property).ValueKind == JsonValueKind.Null ? null : Choice<T>(property);

		/// <summary>A list of unit names that may be left out (empty).</summary>
		private string[] UnitNames(string property)
		{
			if (!_properties.TryGetValue(property, out var value))
				return Array.Empty<string>();
			if (value.ValueKind != JsonValueKind.Array || value.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String))
				throw Invalid(property, "a list of unit names, such as [ \"Infantry\", \"Mech\" ]", value);
			return value.EnumerateArray().Select(item => item.GetString()).ToArray();
		}

		private InvalidDataException Invalid(string property, string expected, JsonElement value) =>
			new InvalidDataException($"{_where}: \"{property}\" must be {expected}, not {value.GetRawText()}.");
	}
}
