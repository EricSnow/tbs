using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Core.Maps
{
	/// <summary>
	/// The map a game is played on with everything on it: terrain, buildings and units (#134).
	/// It answers questions about them and keeps its list of units in step when units leave
	/// or join the map (#181); the rules, and whose turn it is, are elsewhere.
	/// </summary>
	internal sealed class Battlefield
	{
		private readonly Terrain[,] _terrains;
		private readonly Building[,] _buildings;
		private readonly List<Unit> _units;

		/// <param name="terrains">Terrain of each tile, indexed [y, x].</param>
		/// <param name="buildings">Building on each tile, or null, indexed [y, x].</param>
		/// <param name="units">
		/// The units on the map. Not copied: the battlefield adds to it and removes from it as units
		/// join and leave the map, and nothing else may.
		/// </param>
		internal Battlefield(Terrain[,] terrains, Building[,] buildings, List<Unit> units)
		{
			_terrains = terrains;
			_buildings = buildings;
			_units = units;
			Height = terrains.GetLength(0);
			Width = terrains.GetLength(1);
		}

		/// <summary>Width in tiles.</summary>
		internal int Width { get; }

		/// <summary>Height in tiles.</summary>
		internal int Height { get; }

		/// <summary>The units on the map; those aboard a carrier aren't on it.</summary>
		internal IReadOnlyList<Unit> Units => _units;

		/// <summary>The buildings in reading order (row by row), which the AI's choice between equal ones relies on.</summary>
		internal IEnumerable<Building> AllBuildings => _buildings.Cast<Building>().Where(b => b != null);

		/// <summary>Whether a tile position is on the map.</summary>
		internal bool Contains(Point tile) => tile.X >= 0 && tile.Y >= 0 && tile.X < Width && tile.Y < Height;

		/// <summary>The terrain of a tile on the map.</summary>
		internal Terrain TerrainAt(Point tile) => _terrains[tile.Y, tile.X];

		/// <summary>The building on a tile on the map, or null.</summary>
		internal Building BuildingAt(Point tile) => _buildings[tile.Y, tile.X];

		/// <summary>The unit on a tile, or null.</summary>
		internal Unit UnitAt(Point tile) => Units.FirstOrDefault(u => u.Position == tile);

		/// <summary>
		/// One unit attacks another from where it stands, and whoever is destroyed, by the attack
		/// or the counter-attack, leaves the map.
		/// </summary>
		internal void Attack(Unit attacker, Unit target)
		{
			attacker.Attack(target, this);
			if (attacker.Life <= 0)
				_units.Remove(attacker);
			if (target.Life <= 0)
				_units.Remove(target);
		}

		/// <summary>A unit on the carrier's tile boards it, leaving the map.</summary>
		internal void Board(Unit unit, Unit carrier)
		{
			unit.Board(carrier);
			_units.Remove(unit);
		}

		/// <summary>
		/// Carries out a drop that <see cref="Unit.PlanDrop"/> planned: each unit gets off its
		/// carrier onto its tile, back on the map.
		/// </summary>
		internal void Drop(IEnumerable<(Unit Unit, Point Tile)> plan)
		{
			foreach (var (unit, tile) in plan)
			{
				unit.DropAt(tile);
				_units.Add(unit);
			}
		}

		/// <summary>A unit joins another of its type (see <see cref="Unit.MergeInto"/>), leaving the map.</summary>
		internal void Merge(Unit unit, Unit into)
		{
			unit.MergeInto(into);
			_units.Remove(unit);
		}

		/// <summary>
		/// A player buys a unit on a tile: it is paid for and put on the map, done for the turn.
		/// </summary>
		/// <returns>The unit, or null when the type is unknown or the player can't pay for it.</returns>
		internal Unit Buy(UnitCatalog catalog, string type, Player player, Point tile)
		{
			var unit = catalog.Create(type, player, tile, true);
			if (unit == null)
				return null;
			unit.Moved = true;
			_units.Add(unit);
			return unit;
		}

		/// <summary>A unit on the map is destroyed where it stands, with anything aboard, like a plane out of gas (#151).</summary>
		internal void Destroy(Unit unit)
		{
			unit.Die();
			_units.Remove(unit);
		}

		/// <summary>Takes a player's units off the map, when they are out of the game.</summary>
		internal void RemoveUnitsOf(Player player) => _units.RemoveAll(u => u.Player == player);

		/// <summary>
		/// Puts back the units that were on the map, in their order, when a move is taken back (#224).
		/// </summary>
		internal void Restore(IEnumerable<Unit> onMap)
		{
			_units.Clear();
			_units.AddRange(onMap);
		}
	}
}
