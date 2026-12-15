using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.IO;
using TBS.Core.Players;

namespace TBS.Core.Units
{
	/// <summary>
	/// The unit types a game is played with: their definitions from Units.xml and the
	/// damage each type does to every other. Load one per game and pass it on (#90).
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

		/// <summary>Loads the unit definitions from Content/Units.xml in the game folder.</summary>
		public static UnitCatalog Load() => Load(PhysicalFileSystem.Instance, GamePaths.UnitsFile);

		/// <summary>Loads the unit definitions from a Units.xml file.</summary>
		internal static UnitCatalog Load(IFileSystem fileSystem, string unitsFile)
		{
			// Units.xml never needs a DTD; refusing them rules out entity tricks
			// (huge expansions, external files) from an edited or replaced file.
			var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit };
			using (var stream = fileSystem.OpenRead(unitsFile))
			using (var reader = XmlReader.Create(stream, settings))
				return FromXml(XDocument.Load(reader));
		}

		/// <summary>Reads the unit definitions from a Units.xml document and builds the damage chart.</summary>
		/// <exception cref="InvalidDataException">A unit can't be read, or can carry a type that isn't a unit.</exception>
		internal static UnitCatalog FromXml(XDocument doc)
		{
			var root = doc.Element("Units");
			if (root == null)
				throw new InvalidDataException("Error in units XML file. No <Units> root.");

			var definitions = root.Elements().Select(UnitDefinition.FromXml).ToDictionary(d => d.Name);
			foreach (var carrier in definitions.Values)
				foreach (var cargo in carrier.CanCarry.Where(c => !definitions.ContainsKey(c)))
					throw new InvalidDataException($"Units.xml: unit '{carrier.Name}' can carry '{cargo}', which is not a unit.");
			return new UnitCatalog(definitions, BuiltInDamageChart());
		}

		// Moves to a data file next to Units.xml in #90 step 7.
		private static Dictionary<(string, string), (int, int)> BuiltInDamageChart()
		{
			var info = new[] { "Infantry", "Mech", "Bike", "Recon", "Flare", "Anti-Air", "Tank", "Medium Tank", "War Tank", "Artillery", "Anti-Tank", "Rocket Truck", "Missile Truck", "Rig", "Fighter", "Bomber", "Seaplane", "Duster", "Battle Copter", "Transport Copter", "Gunboat", "Cruiser", "Submarine", "Carrier", "Battleship", "Lander", "Cruise Missile" };
			var data = new[]
			{
				new[] {   0,55, 0,45, 0,45, 0,12, 0,10, 0, 3, 0, 5, 0, 5, 0, 1, 0,10, 0,30, 0,20, 0,20, 0,14,-1,-1,-1,-1,-1,-1,-1,-1, 0, 8, 0,30,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {   0,65, 0,55, 0,55,85,18,80,15,55, 5,55, 8,25, 5,15, 1,70,15,55,35,85,35,85,35,75,20,-1,-1,-1,-1,-1,-1,-1,-1, 0,12, 0,35,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {   0,65, 0,55, 0,55, 0,18, 0,15, 0, 5, 0, 8, 0, 5, 0, 1, 0,15, 0,35, 0,35, 0,35, 0,20,-1,-1,-1,-1,-1,-1,-1,-1, 0,12, 0,35,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {   0,75, 0,65, 0,65, 0,35, 0,30, 0, 8, 0, 8, 0, 5, 0, 1, 0,45, 0,25, 0,55, 0,55, 0,45,-1,-1,-1,-1,-1,-1,-1,-1, 0,18, 0,35,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {   0,80, 0,70, 0,70, 0,60, 0,50, 0,45, 0,10, 0, 5, 0, 1, 0,45, 0,25, 0,55, 0,55, 0,45,-1,-1,-1,-1,-1,-1,-1,-1, 0,18, 0,35,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {  105,0,105,0,105,0,60, 0,50, 0,45, 0,15, 0,10, 0, 5, 0,50, 0,25, 0,55, 0,55, 0,50, 0,70,-1,70,-1,75,-1,75,-1,105,0,120,0,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {   0,75, 0,70, 0,70,85,40,80,35,75, 8,55, 8,35, 5,20, 1,70,15,55,35,85,35,85,35,75,20,-1,-1,-1,-1,-1,-1,-1,-1, 0,18, 0,40,55, 0, 9, 0, 9, 0, 8, 0, 8, 0,18, 0, -1,-1 },
				new[] {   0,90, 0,80, 0,80,95,40,90,35,90, 8,70, 8,55, 5,35, 1,70,15,55,35,85,35,85,35,75,20,-1,-1,-1,-1,-1,-1,-1,-1, 0,24, 0,40,55, 0,12, 0,12, 0,10, 0,10, 0,22, 0, -1,-1 },
				new[] { 0,105,0,95,0,95,105,45,105,40,105,10,85,10,75,10,55, 1,70,15,55,35,85,35,85,35,75,20,-1,-1,-1,-1,-1,-1,-1,-1, 0,35, 0,45,65, 0,14, 0,14, 0,12, 0,12, 0,28, 0, -1,-1 },
				new[] {  90, 0,85, 0,85, 0,80, 0,75, 0,65, 0,60, 0,45, 0,35, 0,75, 0,55, 0,80, 0,80, 0,70, 0,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,100,0,55, 0,55, 0,45, 0,45, 0,65, 0, -1,-1 },
				new[] {  75, 0,65, 0,65, 0,75, 0,75, 0,75, 0,75, 0,65, 0,55, 0,65, 0,55, 0,70, 0,70, 0,65, 0,-1,-1,-1,-1,-1,-1,-1,-1,45, 0,55, 0,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {  95, 0,90, 0,90, 0,90, 0,85, 0,75, 0,70, 0,55, 0,45, 0,80, 0,65, 0,85, 0,85, 0,80, 0,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,105,0,65, 0,65, 0,55, 0,55, 0,75, 0, -1,-1 },
				new[] {  -1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,100,0,100,0,100,0,100,0,120,0,120,0,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				// Rig: the same machine gun as Infantry (#41).
				new[] {   0,55, 0,45, 0,45, 0,12, 0,10, 0, 3, 0, 5, 0, 5, 0, 1, 0,10, 0,30, 0,20, 0,20, 0,14,-1,-1,-1,-1,-1,-1,-1,-1, 0, 8, 0,30,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {  -1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,55, 0,65, 0,65, 0,80, 0,120,0,120,0,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {  115,0,110,0,110,0,105,0,105,0,85, 0,105,0,95, 0,75, 0,105,0,80, 0,105,0,95, 0,105,0,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,120,0,50, 0,95, 0,85, 0,85, 0,95, 0, -1,-1 },
				new[] {  90, 0,85, 0,85, 0,80, 0,80, 0,45, 0,75, 0,65, 0,55, 0,70, 0,50, 0,80, 0,70, 0,75, 0,45, 0,55, 0,55, 0,65, 0,85, 0,95, 0,105,0,40, 0,55, 0,65, 0,45, 0,85, 0, -1,-1 },
				new[] {  55, 0,45, 0,45, 0,18, 0,15, 0, 5, 0, 8, 0, 5, 0, 1, 0,15, 0, 5, 0,20, 0,20, 0,15, 0,40, 0,45, 0,45, 0,55, 0,75, 0,90, 0,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {   0,75, 0,65, 0,65,75,30,75,30,10, 1,70, 8,45, 8,35, 1,65,25,20, 1,75,35,55,25,70,20,-1,-1,-1,-1,-1,-1,-1,-1, 0,65, 0,85,85, 0, 5, 0,25, 0,25, 0,25, 0,25, 0, -1,-1 },
				new[] {  -1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {  115,0,110,0,110,0,105,0,105,0,85, 0,105,0,95, 0,75, 0,105,0,80, 0,105,0,95, 0,105,0,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,75, 0,40, 0,40, 0,40, 0,40, 0,55, 0, -1,-1 },
				new[] {  -1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,0,105,0,105,0,105,0,105,0,120,0,120,85, 0,28, 0,95, 0,38, 0,38, 0,40, 0, -1,-1 },
				new[] {  115,0,110,0,110,0,105,0,105,0,85, 0,105,0,95, 0,75, 0,105,0,80, 0,105,0,95, 0,105,0,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,120,0,20, 0,55, 0,110,0,80, 0,85, 0, -1,-1 },
				new[] {  -1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, 0,35, 0,35, 0,40, 0,40, 0,45, 0,55,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				new[] {  75, 0,70, 0,70, 0,70, 0,70, 0,65, 0,65, 0,50, 0,40, 0,70, 0,55, 0,75, 0,75, 0,65, 0,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,95, 0,65, 0,65, 0,50, 0,45, 0,75, 0, -1,-1 },
				new[] {  -1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1, -1,-1 },
				// Cruise Missile: the Bomber's values against ground and sea units, the Fighter's against aircraft (#52). Its own column is -1: any armed unit destroys it instead (Unit.Damage).
				new[] { 115,0,110,0,110,0,105,0,105,0,85,0,105,0,95,0,75,0,105,0,80,0,105,0,95,0,105,0,55,0,65,0,65,0,80,0,120,0,120,0,120,0,50,0,95,0,85,0,85,0,95,0,-1,-1 }
			};
			var chart = new Dictionary<(string, string), (int, int)>();
			for (var atk = 0; atk < info.Length; ++atk)
				for (var def = 0; def < info.Length; ++def)
					chart.Add((info[atk], info[def]), (data[atk][def * 2], data[atk][def * 2 + 1]));
			return chart;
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
		internal Dictionary<string, int> GetPrices(string building) =>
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
