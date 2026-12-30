using System;

namespace TBS.Core.Maps
{
	/// <summary>
	/// The one-character codes that stand for terrains in map files and saved games:
	/// a terrain's index in the table from <see cref="GameData.CreateTerrains"/>,
	/// written 0-9, then a-z.
	/// </summary>
	internal static class TerrainCodes
	{
		/// <summary>Most terrains the codes can tell apart.</summary>
		internal const int MaxTerrains = 36;

		/// <summary>The code for a terrain index.</summary>
		/// <exception cref="ArgumentOutOfRangeException">The index is outside 0 to <see cref="MaxTerrains"/> - 1.</exception>
		internal static char Code(int index)
		{
			if (index < 0 || index >= MaxTerrains)
				throw new ArgumentOutOfRangeException(nameof(index), index, $"A terrain code stands for an index from 0 to {MaxTerrains - 1}.");
			return index < 10 ? (char)('0' + index) : (char)('a' + index - 10);
		}

		/// <summary>The terrain index a code stands for, if it is a code for one of a table's terrains.</summary>
		/// <param name="code">The character read from a file.</param>
		/// <param name="terrainCount">How many terrains the table has.</param>
		/// <param name="index">The index, or -1 when the code stands for none of them.</param>
		internal static bool TryIndex(char code, int terrainCount, out int index)
		{
			index = code >= '0' && code <= '9' ? code - '0'
				: code >= 'a' && code <= 'z' ? code - 'a' + 10
				: -1;
			if (index >= terrainCount)
				index = -1;
			return index >= 0;
		}

		/// <summary>
		/// The code for a terrain, found by its type in a table. The table needn't be the
		/// one the terrain came from: a game in progress may have been loaded with another.
		/// </summary>
		/// <exception cref="ArgumentException">The table has no terrain of that type.</exception>
		internal static char CodeOf(Terrain[] table, Terrain terrain)
		{
			var index = Array.FindIndex(table, t => t.Type == terrain.Type);
			if (index < 0)
				throw new ArgumentException($"The terrain table has no \"{terrain.Type}\".", nameof(table));
			return Code(index);
		}
	}
}
