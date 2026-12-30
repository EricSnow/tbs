using System;
using TBS.Core.Units;

namespace TBS.Core.Maps
{
	/// <summary>
	/// The layout of map files in Content/Maps and the map editor's folder, shared by the
	/// reader (<see cref="Map"/>'s Parse) and the writer (<see cref="MapDocument.ToLines"/>).
	/// </summary>
	/// <remarks>
	/// Map file format (blank lines and lines starting with '#' are ignored):
	/// <code>
	/// name
	/// width
	/// height
	/// player 1 version   (four lines, one per player slot: its colour from 1 to 5, or 0 = slot unused)
	/// ...
	/// terrain rows       (height lines of width characters, see TerrainCodes and GameData.CreateTerrains)
	/// y,x,player,buildingType       (buildings; player 0 = neutral)
	/// y,x,player,unitType,life      (units; life from 1 to 10)
	/// y,x,player,unitType,life,aboard   (a unit aboard the carrier on that tile)
	/// allowed:unitType;unitType...      (optional: the only units that can be bought)
	/// </code>
	/// A tile has at most one building and one unit (besides the units aboard it).
	/// Units aboard follow their carrier and board it in the order listed; they
	/// must be of a type it carries, fit in its room and belong to its player.
	/// Without an "allowed" line, every unit can be bought.
	/// </remarks>
	internal static class MapFileFormat
	{
		/// <summary>How many player lines a file has, used or not: the most players a map can have.</summary>
		internal const int PlayerSlots = 4;

		/// <summary>The index of the first player line, after the name, width and height.</summary>
		internal const int FirstPlayerLine = 3;

		/// <summary>How many lines come before the terrain rows.</summary>
		internal const int HeaderLines = FirstPlayerLine + PlayerSlots;

		/// <summary>The last field of a unit line for a unit aboard the carrier on its tile.</summary>
		internal const string AboardField = "aboard";

		/// <summary>What the line with the units that can be bought starts with (#128).</summary>
		internal const string AllowedPrefix = "allowed:";

		/// <summary>What separates the unit types on that line.</summary>
		internal const char AllowedSeparator = ';';

		/// <summary>A unit's life from its life in a file, which counts in tenths of full health.</summary>
		internal static int LifeFromFile(int tenths) => tenths * 10;

		/// <summary>
		/// A unit's life as written in a file: tenths, rounded up as players see it, and at
		/// least <see cref="MapDocument.MinLife"/>, since a file can't place a unit with none.
		/// </summary>
		internal static int LifeInFile(Unit unit) => Math.Max(MapDocument.MinLife, unit.ShownLife);
	}
}
