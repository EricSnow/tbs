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
	/// Warnings: a player with no factory and no units, who would lose at once.
	/// </remarks>
	public static class MapChecks
	{
		private const int Headquarters = 0;
		private const int Factory = 2;

		/// <summary>Lists the map's problems: errors first, then warnings. Empty when there are none.</summary>
		public static IReadOnlyList<MapProblem> Check(MapDocument document, Terrain[] terrainTypes)
		{
			var problems = new List<MapProblem>();

			if (string.IsNullOrWhiteSpace(document.Name) || document.Name.Trim().StartsWith("#"))
				problems.Add(Error(Strings.MapCheck_InvalidName));

			foreach (var hq in document.Buildings.Where(b => b.Value.Type == Headquarters && b.Value.Owner == 0))
				problems.Add(Error(string.Format(Strings.MapCheck_NeutralHeadquarters, hq.Key.X + 1, hq.Key.Y + 1)));

			for (var player = 1; player <= document.PlayerCount; ++player)
			{
				var owner = player;
				var headquarters = document.Buildings.Count(b => b.Value.Type == Headquarters && b.Value.Owner == owner);
				if (headquarters == 0)
					problems.Add(Error(string.Format(Strings.MapCheck_NoHeadquarters, player)));
				else if (headquarters > 1)
					problems.Add(Error(string.Format(Strings.MapCheck_SeveralHeadquarters, player, headquarters)));
			}

			foreach (var unit in document.Units.OrderBy(u => u.Key.Y).ThenBy(u => u.Key.X))
			{
				var terrain = terrainTypes[document.TerrainAt(unit.Key)];
				if (!CanStandOn(document.Catalog, unit.Value.Type, terrain))
					problems.Add(Error(string.Format(Strings.MapCheck_UnitOnBadTerrain,
						DisplayNames.Unit(unit.Value.Type), unit.Key.X + 1, unit.Key.Y + 1, DisplayNames.Terrain(terrain.Type))));
			}

			foreach (var carrier in document.Units.OrderBy(u => u.Key.Y).ThenBy(u => u.Key.X))
				problems.AddRange(CheckCargo(document.Catalog, carrier.Key, carrier.Value, document.CargoAt(carrier.Key)));

			for (var player = 1; player <= document.PlayerCount; ++player)
			{
				var owner = player;
				if (!document.Buildings.Values.Any(b => b.Type == Factory && b.Owner == owner)
					&& !document.Units.Values.Any(u => u.Owner == owner))
					problems.Add(Warning(string.Format(Strings.MapCheck_NoFactoryNoUnits, player)));
			}

			return problems;
		}

		/// <summary>Boards the units aboard a carrier one by one, with the game's own rule, and reports what doesn't fit.</summary>
		private static IEnumerable<MapProblem> CheckCargo(UnitCatalog catalog, Point tile, PlacedUnit placed, IReadOnlyList<PlacedUnit> cargo)
		{
			if (cargo.Count == 0)
				yield break;
			var player = new Player(placed.Owner, 1);
			var carrier = catalog.Create(placed.Type, player, Vector2.Zero);
			var notCarried = new HashSet<string>();
			var noRoom = false;
			foreach (var aboard in cargo)
			{
				var unit = catalog.Create(aboard.Type, player, Vector2.Zero);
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

		private static bool CanStandOn(UnitCatalog catalog, string unitType, Terrain terrain)
		{
			var unit = catalog.Create(unitType, new Player(1, 1), Vector2.Zero);
			return unit == null
				|| !terrain.MoveCosts.TryGetValue(unit.MovementType, out var cost)
				|| cost >= 0;
		}

		private static MapProblem Error(string message) => new MapProblem(MapProblemSeverity.Error, message);
		private static MapProblem Warning(string message) => new MapProblem(MapProblemSeverity.Warning, message);
	}
}
