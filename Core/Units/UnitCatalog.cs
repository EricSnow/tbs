using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.IO;
using TBS.Core.Maps;
using TBS.Core.Players;

namespace TBS.Core.Units
{
	/// <summary>
	/// The unit types a game is played with: their definitions from Units.json, the
	/// damage each type does to every other from DamageChart.json, and the ranks of
	/// veteran units from Ranks.json (#210). Load one per game and pass it on (#90).
	/// </summary>
	public sealed class UnitCatalog
	{
		private readonly Dictionary<string, UnitDefinition> _units;
		private readonly Dictionary<(string Attacker, string Defender), (int Main, int Secondary)> _damage;

		/// <summary>The unit types that can be bought, when a map limits them (#128).</summary>
		private readonly HashSet<string> _allowed;

		private UnitCatalog(Dictionary<string, UnitDefinition> units, Dictionary<(string, string), (int, int)> damage, Ranks ranks, IEnumerable<string> allowed)
		{
			_units = units;
			_damage = damage;
			Ranks = ranks;
			_allowed = new HashSet<string>(allowed);
		}

		/// <summary>Loads the units from Content/Units.json, Content/DamageChart.json and Content/Ranks.json in the game folder.</summary>
		public static UnitCatalog Load() => Load(PhysicalFileSystem.Instance, GamePaths.UnitsFile, GamePaths.DamageChartFile, GamePaths.RanksFile);

		/// <summary>Loads the units from a Units.json file, a DamageChart.json file and a Ranks.json file.</summary>
		internal static UnitCatalog Load(IFileSystem fileSystem, string unitsFile, string damageChartFile, string ranksFile) =>
			Parse(ReadText(fileSystem, unitsFile), ReadText(fileSystem, damageChartFile), ReadText(fileSystem, ranksFile));

		private static string ReadText(IFileSystem fileSystem, string file)
		{
			using (var reader = new StreamReader(fileSystem.OpenRead(file)))
				return reader.ReadToEnd();
		}

		/// <summary>Reads the unit definitions, the damage chart and the ranks from the texts of a Units.json, a DamageChart.json and a Ranks.json file.</summary>
		/// <exception cref="InvalidDataException">One of them is wrong (see <see cref="UnitDefinitionReader"/>, <see cref="DamageChartReader"/> and <see cref="RanksReader"/>).</exception>
		internal static UnitCatalog Parse(string units, string damageChart, string ranks)
		{
			var definitions = UnitDefinitionReader.ReadAll(units);
			return new UnitCatalog(definitions, DamageChartReader.Read(damageChart, definitions), RanksReader.Read(ranks), definitions.Keys);
		}

		/// <summary>
		/// The same units, of which only <paramref name="types"/> can be bought (#128). The
		/// others can still be on the map, so they are created and fight as usual.
		/// </summary>
		/// <exception cref="ArgumentException">One of the types is unknown.</exception>
		internal UnitCatalog AllowingOnly(IEnumerable<string> types)
		{
			var allowed = types.ToList();
			var unknown = allowed.FirstOrDefault(t => !IsKnown(t));
			if (unknown != null)
				throw new ArgumentException("Unknown unit type: " + unknown, nameof(types));
			return new UnitCatalog(_units, _damage, Ranks, allowed);
		}

		/// <summary>The ranks veteran units reach, and what each gives them (#210).</summary>
		internal Ranks Ranks { get; }

		/// <summary>Every unit type in the catalogue.</summary>
		public IEnumerable<string> Types => _units.Keys;

		/// <summary>The unit types that can be bought, in the catalogue's order: all of them unless the map limits them.</summary>
		internal IEnumerable<string> AllowedTypes => _units.Keys.Where(IsAllowed);

		/// <summary>Whether every unit type can be bought.</summary>
		internal bool AllowsEverything => _allowed.Count == _units.Count;

		/// <summary>Whether a unit type can be bought.</summary>
		internal bool IsAllowed(string type) => _allowed.Contains(type);

		/// <summary>Whether the catalogue has this unit type.</summary>
		internal bool IsKnown(string type) => type != null && _units.ContainsKey(type);

		/// <summary>The data of a unit type, or null for an unknown type.</summary>
		internal UnitDefinition Definition(string type) => IsKnown(type) ? _units[type] : null;

		/// <summary>The price of a unit type, or -1 for an unknown type.</summary>
		internal int Price(string type) => IsKnown(type) ? _units[type].Price : -1;

		/// <summary>The allowed unit types a type of building produces, with their prices.</summary>
		internal Dictionary<string, int> GetPrices(BuildingType building) =>
			_units
				.Where(u => u.Value.Building == building && IsAllowed(u.Key))
				.ToDictionary(u => u.Key, u => u.Value.Price);

		/// <summary>
		/// The same, for a building on a terrain: only the units that can stand there, since a
		/// new unit starts on its building. A map maker can put a Port on plains, say (#173).
		/// </summary>
		internal Dictionary<string, int> GetPrices(BuildingType building, Terrain terrain) =>
			GetPrices(building)
				.Where(p => _units[p.Key].CanStandOn(terrain))
				.ToDictionary(p => p.Key, p => p.Value);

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
		public Unit Create(string type, Player player, Point position, bool pay = false)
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
