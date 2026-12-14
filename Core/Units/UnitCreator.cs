using System.Collections.Generic;
using System.Xml.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.IO;
using TBS.Core.Players;

namespace TBS.Core.Units
{
	/// <summary>
	/// Creates units from the unit data in Units.xml. Forwards to one shared
	/// <see cref="UnitCatalog"/> while the callers move to their own (#90).
	/// </summary>
	public class UnitCreator
	{
		private static UnitCatalog _catalog;

		/// <summary>The shared catalogue, loaded by the last successful <c>Initialize</c>; for the screens until they load their own.</summary>
		public static UnitCatalog Catalog => _catalog;

		/// <summary>
		/// Loads the unit definitions from Content/Units.xml in the game folder.
		/// </summary>
		public static void Initialize() => _catalog = UnitCatalog.Load();

		/// <summary>
		/// Loads the unit definitions from a Units.xml file.
		/// </summary>
		internal static void Initialize(IFileSystem fileSystem, string unitsFile) => _catalog = UnitCatalog.Load(fileSystem, unitsFile);

		/// <summary>
		/// Loads the unit definitions from a Units.xml document; a bad document leaves the current units in place.
		/// </summary>
		public static void Initialize(XDocument doc) => _catalog = UnitCatalog.FromXml(doc);

		internal static Dictionary<string, int> GetPrices(string building) => _catalog.GetPrices(building);

		internal static (int Main, int Secondary) Damage(Unit u1, Unit u2) => _catalog.Damage(u1, u2);

		/// <inheritdoc cref="UnitCatalog.BaseDamage"/>
		internal static int BaseDamage(string attacker, string defender) => _catalog.BaseDamage(attacker, defender);

		/// <summary>Every unit type in the unit data.</summary>
		public static IEnumerable<string> Types => _catalog.Types;

		/// <summary>Whether the unit data has this unit type.</summary>
		internal static bool IsKnown(string type) => _catalog.IsKnown(type);

		/// <summary>The data of a unit type, or null for an unknown type.</summary>
		internal static UnitDefinition Definition(string type) => _catalog.Definition(type);

		internal static int Price(string type) => _catalog.Price(type);

		/// <summary>Creates a unit for a player; with <paramref name="pay"/>, charges its price. Returns null for an unknown type or when the player can't pay.</summary>
		public static Unit Unit(string type, Player player, Vector2 position, bool pay = false) =>
			_catalog.Create(type, player, position, pay);
	}
}
