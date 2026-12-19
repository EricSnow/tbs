using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Units;

namespace TBS.Core.Maps
{
	/// <summary>
	/// The map a game is played on with everything on it: terrain, buildings and units (#134).
	/// It only answers questions about them; the rules, and whose turn it is, are elsewhere.
	/// </summary>
	internal sealed class Battlefield
	{
		/// <param name="terrains">Terrain of each tile, indexed [y, x].</param>
		/// <param name="buildings">Building on each tile, or null, indexed [y, x].</param>
		/// <param name="units">The units on the map. Not copied: adding to or removing from <see cref="Units"/> changes it.</param>
		internal Battlefield(Terrain[,] terrains, Building[,] buildings, List<Unit> units)
		{
			Terrains = terrains;
			Buildings = buildings;
			Units = units;
			Height = terrains.GetLength(0);
			Width = terrains.GetLength(1);
		}

		/// <summary>Terrain of each tile, indexed [y, x], for the rules that still take it separately.</summary>
		internal Terrain[,] Terrains { get; }

		/// <summary>Building on each tile, or null, indexed [y, x], for the rules that still take it separately.</summary>
		internal Building[,] Buildings { get; }

		/// <summary>Width in tiles.</summary>
		internal int Width { get; }

		/// <summary>Height in tiles.</summary>
		internal int Height { get; }

		/// <summary>The units on the map; those aboard a carrier aren't on it.</summary>
		internal List<Unit> Units { get; }

		/// <summary>The buildings in reading order (row by row), which the AI's choice between equal ones relies on.</summary>
		internal IEnumerable<Building> AllBuildings => Buildings.Cast<Building>().Where(b => b != null);

		/// <summary>Whether a tile position is on the map.</summary>
		internal bool Contains(Point tile) => tile.X >= 0 && tile.Y >= 0 && tile.X < Width && tile.Y < Height;

		/// <summary>The terrain of a tile on the map.</summary>
		internal Terrain TerrainAt(Point tile) => Terrains[tile.Y, tile.X];

		/// <summary>The building on a tile on the map, or null.</summary>
		internal Building BuildingAt(Point tile) => Buildings[tile.Y, tile.X];

		/// <summary>The unit on a tile, or null.</summary>
		internal Unit UnitAt(Point tile) => Units.FirstOrDefault(u => u.Position == tile);
	}
}
