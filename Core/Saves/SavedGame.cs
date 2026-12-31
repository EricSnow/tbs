using System.Collections.Generic;

namespace TBS.Core.Saves
{
	/// <summary>
	/// A game in progress as a save file holds it (#95): plain data, with nothing left to
	/// look up but the terrain and unit types. <c>SAVE_FORMAT.md</c> describes the file.
	/// </summary>
	/// <param name="Version">The format's version: <see cref="CurrentVersion"/> when the game was saved.</param>
	/// <param name="Map">The map's title, to suggest a name when the game is saved again; the map itself is in the other values.</param>
	/// <param name="Day">The day, starting at 1.</param>
	/// <param name="CurrentPlayer">Number (1-based) of the player whose turn it is, always a human.</param>
	/// <param name="Players">The players, in turn order.</param>
	/// <param name="Terrain">The map's rows, top to bottom, with one character per tile as in map files.</param>
	/// <param name="Buildings">The buildings: each player's, in the order they got them, then the neutral ones.</param>
	/// <param name="Units">The units, including those aboard a carrier: each player's, in the order they got them.</param>
	/// <param name="UnitsOnMap">Indexes in <paramref name="Units"/> of those on the map, in the order the game goes through them.</param>
	/// <param name="AllowedUnits">The only unit types that can be bought (#128), or null for all of them, as in version 1 files, which don't have it.</param>
	/// <param name="Fog">Whether the game is played with fog of war (#185); false in version 1 and 2 files, which don't have it.</param>
	/// <param name="DayLimit">The game's <see cref="Session.MatchRules.DayLimit"/> (#234), or null for none, as in files before version 5.</param>
	/// <param name="CaptureLimit">The game's <see cref="Session.MatchRules.CaptureLimit"/> (#235), or null for none, as in files before version 5.</param>
	internal sealed record SavedGame(
		int Version,
		string Map,
		int Day,
		int CurrentPlayer,
		IReadOnlyList<SavedPlayer> Players,
		IReadOnlyList<string> Terrain,
		IReadOnlyList<SavedBuilding> Buildings,
		IReadOnlyList<SavedUnit> Units,
		IReadOnlyList<int> UnitsOnMap,
		IReadOnlyList<string> AllowedUnits = null,
		bool Fog = false,
		int? DayLimit = null,
		int? CaptureLimit = null)
	{
		/// <summary>The version of the format this version of the game writes. Raise it when the format changes.</summary>
		internal const int CurrentVersion = 5;
	}
}
