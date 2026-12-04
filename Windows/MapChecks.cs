using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Localization;

namespace TBS
{
	internal enum MapProblemSeverity
	{
		/// <summary>The map can't be played; saving is refused.</summary>
		Error,

		/// <summary>The map works but is probably not what the author wants; saving asks first.</summary>
		Warning,
	}

	/// <summary>A problem found by <see cref="MapChecks"/>, with a message for the map's author.</summary>
	internal readonly record struct MapProblem(MapProblemSeverity Severity, string Message);

	/// <summary>
	/// Checks a map in the editor before it is saved.
	/// </summary>
	/// <remarks>
	/// Errors: an empty name or one starting with '#' (map files would misread
	/// it), a player without exactly one headquarters, a headquarters with no
	/// owner, a unit on terrain it can't stand on.
	/// Warnings: a player with no factory and no units, who would lose at once.
	/// </remarks>
	internal static class MapChecks
	{
		private const int Headquarters = 0;
		private const int Factory = 2;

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
				if (!CanStandOn(unit.Value.Type, terrain))
					problems.Add(Error(string.Format(Strings.MapCheck_UnitOnBadTerrain,
						DisplayNames.Unit(unit.Value.Type), unit.Key.X + 1, unit.Key.Y + 1, DisplayNames.Terrain(terrain.Type))));
			}

			for (var player = 1; player <= document.PlayerCount; ++player)
			{
				var owner = player;
				if (!document.Buildings.Values.Any(b => b.Type == Factory && b.Owner == owner)
					&& !document.Units.Values.Any(u => u.Owner == owner))
					problems.Add(Warning(string.Format(Strings.MapCheck_NoFactoryNoUnits, player)));
			}

			return problems;
		}

		private static bool CanStandOn(string unitType, Terrain terrain)
		{
			var unit = UnitCreator.Unit(unitType, new Player(1, 1), Vector2.Zero);
			return unit == null
				|| !terrain.MoveCosts.TryGetValue(unit.MovementType, out var cost)
				|| cost >= 0;
		}

		private static MapProblem Error(string message) => new MapProblem(MapProblemSeverity.Error, message);
		private static MapProblem Warning(string message) => new MapProblem(MapProblemSeverity.Warning, message);
	}
}
