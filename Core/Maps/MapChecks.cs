using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Core.Maps
{
	/// <summary>
	/// Checks a map in the editor before it is saved.
	/// </summary>
	/// <remarks>
	/// Errors: an empty name or one starting with '#' (map files would misread
	/// it), a player without exactly one headquarters, a headquarters with no
	/// owner, a unit on terrain it can't stand on, a unit aboard a carrier that
	/// doesn't carry its type, a carrier with more aboard than it has room for.
	/// (Only empty units can be aboard, as the document can't put units aboard
	/// units that are aboard.)
	/// And, with the units the map allows (#128): no unit allowed, a player with no unit
	/// and no building that makes an allowed one, who would lose at once.
	/// Warnings: no allowed unit can capture, a type of building on the map that makes
	/// nothing allowed, a unit on the map whose type isn't allowed, a building on
	/// terrain that some of the units it makes can't stand on.
	/// </remarks>
	public static class MapChecks
	{
		/// <summary>Lists the map's problems: errors first, then warnings. Empty when there are none.</summary>
		public static IReadOnlyList<MapProblem> Check(MapDocument document, Terrain[] terrainTypes)
		{
			var problems = new List<MapProblem>();

			if (string.IsNullOrWhiteSpace(document.Name) || document.Name.Trim().StartsWith("#"))
				problems.Add(Error(Strings.MapCheck_InvalidName));

			foreach (var hq in document.Buildings.Where(b => b.Value.Type == BuildingType.Headquarter && b.Value.Owner == 0))
				problems.Add(Error(string.Format(Strings.MapCheck_NeutralHeadquarters, hq.Key.X + 1, hq.Key.Y + 1)));

			for (var player = 1; player <= document.PlayerCount; ++player)
			{
				var owner = player;
				var headquarters = document.Buildings.Count(b => b.Value.Type == BuildingType.Headquarter && b.Value.Owner == owner);
				if (headquarters == 0)
					problems.Add(Error(string.Format(Strings.MapCheck_NoHeadquarters, player)));
				else if (headquarters > 1)
					problems.Add(Error(string.Format(Strings.MapCheck_SeveralHeadquarters, player, headquarters)));
			}

			foreach (var unit in document.Units.OrderBy(u => u.Key.Y).ThenBy(u => u.Key.X))
			{
				var terrain = terrainTypes[document.TerrainAt(unit.Key)];
				if (!document.Catalog.Definition(unit.Value.Type).CanStandOn(terrain))
					problems.Add(Error(string.Format(Strings.MapCheck_UnitOnBadTerrain,
						DisplayNames.Unit(unit.Value.Type), unit.Key.X + 1, unit.Key.Y + 1, DisplayNames.Terrain(terrain.Type))));
			}

			foreach (var carrier in document.Units.OrderBy(u => u.Key.Y).ThenBy(u => u.Key.X))
				problems.AddRange(CheckCargo(document.Catalog, carrier.Key, carrier.Value, document.CargoAt(carrier.Key)));

			problems.AddRange(CheckAllowedUnits(document));
			problems.AddRange(CheckWhereUnitsAreMade(document, terrainTypes));

			return problems;
		}

		/// <summary>Reports what can't work with the units the map allows (#128), errors first.</summary>
		private static IEnumerable<MapProblem> CheckAllowedUnits(MapDocument document)
		{
			// Everything below would follow from this, so it is enough to say.
			if (!document.AllowsAnyUnit)
			{
				yield return Error(Strings.MapCheck_NoUnitAllowed);
				yield break;
			}

			var catalog = document.Catalog;
			for (var player = 1; player <= document.PlayerCount; ++player)
			{
				var owner = player;
				if (!document.Units.Values.Any(u => u.Owner == owner)
					&& !document.Buildings.Values.Any(b => b.Owner == owner && catalog.GetPrices(b.Type).Count > 0))
					yield return Error(string.Format(Strings.MapCheck_NoUnitsAndNoWayToMakeThem, player));
			}

			if (!catalog.AllowedTypes.Any(t => catalog.Definition(t).CanCapture))
				yield return Warning(Strings.MapCheck_NoneCanCapture);

			foreach (var building in document.Buildings.Values.Select(b => b.Type).Distinct().OrderBy(b => b))
				if (catalog.GetPrices(building).Count == 0 && catalog.Types.Any(t => catalog.Definition(t).Building == building))
					yield return Warning(string.Format(Strings.MapCheck_BuildingMakesNothing, DisplayNames.Building(building)));

			var placed = document.Units.SelectMany(u => document.CargoAt(u.Key).Prepend(u.Value)).Select(u => u.Type).ToHashSet();
			foreach (var type in document.UnitTypes.Where(t => placed.Contains(t) && !document.IsAllowed(t)))
				yield return Warning(string.Format(Strings.MapCheck_PlacedNotAllowed, DisplayNames.Unit(type)));
		}

		/// <summary>Warns about buildings on terrain that some of their units can't stand on, so can't be built there (#173).</summary>
		private static IEnumerable<MapProblem> CheckWhereUnitsAreMade(MapDocument document, Terrain[] terrainTypes)
		{
			foreach (var building in document.Buildings.OrderBy(b => b.Key.Y).ThenBy(b => b.Key.X))
			{
				var terrain = terrainTypes[document.TerrainAt(building.Key)];
				var type = building.Value.Type;
				if (document.Catalog.GetPrices(type, terrain).Count < document.Catalog.GetPrices(type).Count)
					yield return Warning(string.Format(Strings.MapCheck_BuildingOnBadTerrain,
						DisplayNames.Building(type), building.Key.X + 1, building.Key.Y + 1, DisplayNames.Terrain(terrain.Type)));
			}
		}

		/// <summary>Boards the units aboard a carrier one by one, with the game's own rule, and reports what doesn't fit.</summary>
		private static IEnumerable<MapProblem> CheckCargo(UnitCatalog catalog, Point tile, PlacedUnit placed, IReadOnlyList<PlacedUnit> cargo)
		{
			if (cargo.Count == 0)
				yield break;
			var player = new Player(placed.Owner, 1);
			var carrier = catalog.Create(placed.Type, player, Point.Zero);
			var notCarried = new HashSet<string>();
			var noRoom = false;
			foreach (var aboard in cargo)
			{
				var unit = catalog.Create(aboard.Type, player, Point.Zero);
				switch (unit.CanBoard(carrier))
				{
					case BoardCheck.Allowed:
						unit.Board(carrier);
						break;
					case BoardCheck.NoRoom:
						noRoom = true;
						break;
					default:
						if (notCarried.Add(aboard.Type))
							yield return Error(string.Format(Strings.MapCheck_CargoNotCarried,
								DisplayNames.Unit(placed.Type), tile.X + 1, tile.Y + 1, DisplayNames.Unit(aboard.Type)));
						break;
				}
			}
			if (noRoom)
				yield return Error(string.Format(Strings.MapCheck_CargoNoRoom, DisplayNames.Unit(placed.Type), tile.X + 1, tile.Y + 1));
		}

		private static MapProblem Error(string message) => new MapProblem(MapProblemSeverity.Error, message);
		private static MapProblem Warning(string message) => new MapProblem(MapProblemSeverity.Warning, message);
	}
}
