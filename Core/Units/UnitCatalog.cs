using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.IO;
using TBS.Core.Maps;
using TBS.Core.Players;

namespace TBS.Core.Units
{
	/// <summary>
	/// The unit types a game is played with: their definitions from Units.xml and the
	/// damage each type does to every other from DamageChart.xml. Load one per game
	/// and pass it on (#90).
	/// </summary>
	public sealed class UnitCatalog
	{
		private readonly Dictionary<string, UnitDefinition> _units;
		private readonly Dictionary<(string Attacker, string Defender), (int Main, int Secondary)> _damage;

		private UnitCatalog(Dictionary<string, UnitDefinition> units, Dictionary<(string, string), (int, int)> damage)
		{
			_units = units;
			_damage = damage;
		}

		/// <summary>Loads the units from Content/Units.xml and Content/DamageChart.xml in the game folder.</summary>
		public static UnitCatalog Load() => Load(PhysicalFileSystem.Instance, GamePaths.UnitsFile, GamePaths.DamageChartFile);

		/// <summary>Loads the units from a Units.xml file and a DamageChart.xml file.</summary>
		internal static UnitCatalog Load(IFileSystem fileSystem, string unitsFile, string damageChartFile) =>
			FromXml(ReadXml(fileSystem, unitsFile), ReadXml(fileSystem, damageChartFile));

		private static XDocument ReadXml(IFileSystem fileSystem, string file)
		{
			// The unit files never need a DTD; refusing them rules out entity tricks
			// (huge expansions, external files) from an edited or replaced file.
			var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit };
			using (var stream = fileSystem.OpenRead(file))
			using (var reader = XmlReader.Create(stream, settings))
				return XDocument.Load(reader);
		}

		/// <summary>Reads the unit definitions from a Units.xml document and the damage chart from a DamageChart.xml one.</summary>
		/// <exception cref="InvalidDataException">A unit can't be read, can carry a type that isn't a unit, or the damage chart is wrong (see <see cref="DamageChart"/>).</exception>
		internal static UnitCatalog FromXml(XDocument doc, XDocument damageChart)
		{
			var root = doc.Element("Units");
			if (root == null)
				throw new InvalidDataException("Error in units XML file. No <Units> root.");

			var definitions = root.Elements().Select(UnitDefinition.FromXml).ToDictionary(d => d.Name);
			foreach (var carrier in definitions.Values)
				foreach (var cargo in carrier.CanCarry.Where(c => !definitions.ContainsKey(c)))
					throw new InvalidDataException($"Units.xml: unit '{carrier.Name}' can carry '{cargo}', which is not a unit.");
			return new UnitCatalog(definitions, DamageChart.Read(damageChart, definitions));
		}

		/// <summary>Every unit type in the catalogue.</summary>
		public IEnumerable<string> Types => _units.Keys;

		/// <summary>Whether the catalogue has this unit type.</summary>
		internal bool IsKnown(string type) => type != null && _units.ContainsKey(type);

		/// <summary>The data of a unit type, or null for an unknown type.</summary>
		internal UnitDefinition Definition(string type) => IsKnown(type) ? _units[type] : null;

		/// <summary>The price of a unit type, or -1 for an unknown type.</summary>
		internal int Price(string type) => IsKnown(type) ? _units[type].Price : -1;

		/// <summary>The unit types a type of building produces, with their prices.</summary>
		internal Dictionary<string, int> GetPrices(BuildingType building) =>
			_units
				.Where(u => u.Value.Building == building)
				.ToDictionary(u => u.Key, u => u.Value.Price);

		/// <summary>
		/// The base damage the attacker's main and secondary weapons do to the defender
		/// (as a percentage of the defender's health, at full health); -1 when that weapon can't hit it.
		/// </summary>
		internal (int Main, int Secondary) Damage(Unit attacker, Unit defender) => _damage[(attacker.Type, defender.Type)];

		/// <summary>
		/// The base damage one unit type does to another with its best weapon (as a
		/// percentage of the defender's health, at full health), or 0 if it can't hurt it.
		/// </summary>
		internal int BaseDamage(string attacker, string defender)
		{
			if (!_damage.TryGetValue((attacker, defender), out var damage))
				return 0;
			return Math.Max(0, Math.Max(damage.Main, damage.Secondary));
		}

		/// <summary>Creates a unit for a player; with <paramref name="pay"/>, charges its price. Returns null for an unknown type or when the player can't pay.</summary>
		public Unit Create(string type, Player player, Vector2 position, bool pay = false)
		{
			var definition = Definition(type);
			if (definition == null)
				return null;
			if (pay)
			{
				if (player.Money < definition.Price)
					return null;
				player.Money -= definition.Price;
			}

			return new Unit(this, definition, player, position);
		}
	}
}
