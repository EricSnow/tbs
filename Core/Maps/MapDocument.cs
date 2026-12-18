using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Core.Maps
{
	/// <summary>
	/// A map being edited: plain data (terrain indexes, buildings, units and player
	/// colours) that the map editor changes and saves. Unlike <see cref="Map"/>, it
	/// has no game objects, so it can be changed freely and tested without graphics.
	/// </summary>
	public sealed class MapDocument
	{
		/// <summary>Most players a map can have.</summary>
		public const int MaxPlayers = 4;
		/// <summary>Number of player colours to choose from.</summary>
		public const int ColourCount = 5;
		/// <summary>Lowest life, in tenths, a placed unit can start with.</summary>
		public const int MinLife = 1;
		/// <summary>Highest life, in tenths, a placed unit can start with (full health).</summary>
		public const int MaxLife = 10;

		/// <summary>Size limits, in tiles, when creating or resizing a map.</summary>
		public const int MinSize = 5;
		/// <summary>Widest a map can be, in tiles.</summary>
		public const int MaxWidth = 30;
		/// <summary>Tallest a map can be, in tiles.</summary>
		public const int MaxHeight = 20;

		private int[,] _terrain;
		private readonly int _terrainTypeCount;
		private UnitCatalog _catalog;
		private readonly List<int> _colours;
		private readonly Dictionary<Point, PlacedBuilding> _buildings = new Dictionary<Point, PlacedBuilding>();
		private readonly Dictionary<Point, PlacedUnit> _units = new Dictionary<Point, PlacedUnit>();
		private readonly Dictionary<Point, List<PlacedUnit>> _cargo = new Dictionary<Point, List<PlacedUnit>>();

		private MapDocument(string name, int[,] terrain, int terrainTypeCount, UnitCatalog catalog, IEnumerable<int> colours)
		{
			_catalog = catalog;
			Name = name;
			_terrainTypeCount = terrainTypeCount;
			_terrain = terrain;
			_colours = colours.ToList();
		}

		/// <summary>
		/// The map's title, the first line of its file. The editor saves the map under
		/// this name, so it is also the file name (see <see cref="Rename"/>).
		/// </summary>
		public string Name { get; private set; }
		/// <summary>The unit types that can be placed (those the map was loaded with), and which of them can be bought.</summary>
		internal UnitCatalog Catalog => _catalog;
		/// <summary>Every unit type in the game, allowed on this map or not.</summary>
		public IEnumerable<string> UnitTypes => _catalog.Types;
		/// <summary>Whether at least one unit type can be bought on this map.</summary>
		public bool AllowsAnyUnit => _catalog.AllowedTypes.Any();
		/// <summary>Width in tiles.</summary>
		public int Width => _terrain.GetLength(1);
		/// <summary>Height in tiles.</summary>
		public int Height => _terrain.GetLength(0);

		/// <summary>The colour (sprite version, 1 to <see cref="ColourCount"/>) of each player, in player order.</summary>
		public IReadOnlyList<int> PlayerColours => _colours;

		/// <summary>Number of players.</summary>
		public int PlayerCount => _colours.Count;

		/// <summary>Whether the document changed since it was opened or last saved.</summary>
		public bool HasUnsavedChanges { get; private set; }

		/// <summary>Buildings by tile.</summary>
		public IReadOnlyDictionary<Point, PlacedBuilding> Buildings => _buildings;
		/// <summary>Units by tile (not counting the units aboard them; see <see cref="CargoAt"/>).</summary>
		public IReadOnlyDictionary<Point, PlacedUnit> Units => _units;

		/// <summary>
		/// Copies a loaded map; its units can be of the types in the map's <see cref="Map.Catalog"/>.
		/// </summary>
		/// <param name="map">The map to copy.</param>
		/// <param name="terrainTypes">The terrain table the map was loaded with, to turn its terrain back into indexes.</param>
		public static MapDocument FromMap(Map map, Terrain[] terrainTypes)
		{
			var terrain = new int[map.Height, map.Width];
			for (var y = 0; y < map.Height; ++y)
				for (var x = 0; x < map.Width; ++x)
				{
					var index = Array.IndexOf(terrainTypes, map.Terrains[y, x]);
					if (index < 0)
						throw new ArgumentException("The map was loaded with a different terrain table.", nameof(terrainTypes));
					terrain[y, x] = index;
				}

			var document = new MapDocument(map.Name, terrain, terrainTypes.Length, map.Catalog, map.Players.Select(p => p.Version));
			for (var y = 0; y < map.Height; ++y)
				for (var x = 0; x < map.Width; ++x)
				{
					var building = map.Buildings[y, x];
					if (building != null)
						document._buildings[new Point(x, y)] = new PlacedBuilding(
							building.Type,
							building.Player?.Number ?? 0);
				}
			foreach (var unit in map.Units)
			{
				var tile = unit.Position;
				document._units[tile] = Placed(unit);
				if (unit.Cargo.Count > 0)
					document._cargo[tile] = unit.Cargo.Select(Placed).ToList();
			}
			return document;
		}

		private static PlacedUnit Placed(Unit unit) =>
			new PlacedUnit(unit.Type, unit.Player.Number, Math.Max(MinLife, (unit.Life + 9) / 10));

		/// <summary>Whether a tile is on the map.</summary>
		public bool Contains(Point tile) => tile.X >= 0 && tile.Y >= 0 && tile.X < Width && tile.Y < Height;

		internal int TerrainAt(Point tile) => _terrain[tile.Y, tile.X];

		internal PlacedBuilding? BuildingAt(Point tile) => _buildings.TryGetValue(tile, out var b) ? b : (PlacedBuilding?)null;

		/// <summary>The unit on a tile, or null.</summary>
		public PlacedUnit? UnitAt(Point tile) => _units.TryGetValue(tile, out var u) ? u : (PlacedUnit?)null;

		/// <summary>The units aboard the unit on a tile, in boarding order; empty when there are none.</summary>
		public IReadOnlyList<PlacedUnit> CargoAt(Point tile) =>
			_cargo.TryGetValue(tile, out var cargo) ? cargo : (IReadOnlyList<PlacedUnit>)Array.Empty<PlacedUnit>();

		/// <summary>Sets a tile's terrain.</summary>
		/// <returns>Whether anything changed.</returns>
		internal bool PaintTerrain(Point tile, int terrain)
		{
			CheckTile(tile);
			if (terrain < 0 || terrain >= _terrainTypeCount)
				throw new ArgumentOutOfRangeException(nameof(terrain));
			if (_terrain[tile.Y, tile.X] == terrain)
				return false;
			_terrain[tile.Y, tile.X] = terrain;
			return Changed();
		}

		/// <summary>Places a building, replacing any building already on the tile.</summary>
		/// <returns>Whether anything changed.</returns>
		internal bool PlaceBuilding(Point tile, BuildingType type, int owner)
		{
			CheckTile(tile);
			if (!Enum.IsDefined(type))
				throw new ArgumentOutOfRangeException(nameof(type));
			CheckOwner(owner, true);
			var building = new PlacedBuilding(type, owner);
			if (_buildings.TryGetValue(tile, out var existing) && existing == building)
				return false;
			_buildings[tile] = building;
			return Changed();
		}

		/// <summary>
		/// Places a unit, replacing any unit already on the tile. A unit of the same
		/// type keeps the units aboard (they change owner with it); a unit of another
		/// type replaces them too.
		/// </summary>
		/// <returns>Whether anything changed.</returns>
		internal bool PlaceUnit(Point tile, string type, int owner, int life)
		{
			CheckTile(tile);
			CheckUnit(type, life);
			CheckOwner(owner, false);
			var unit = new PlacedUnit(type, owner, life);
			var replaces = _units.TryGetValue(tile, out var existing);
			if (replaces && existing == unit)
				return false;
			_units[tile] = unit;
			if (replaces && existing.Type == type && _cargo.TryGetValue(tile, out var cargo))
				_cargo[tile] = cargo.Select(u => u with { Owner = owner }).ToList();
			else
				_cargo.Remove(tile);
			return Changed();
		}

		/// <summary>
		/// Puts a unit aboard the unit on a tile, for that unit's owner, after the units
		/// already aboard. Whether the carrier takes that type and has room is left to
		/// the caller (see <see cref="CanLoad"/>) and to <see cref="MapChecks"/>.
		/// </summary>
		/// <returns>Whether anything changed (always, as a unit is added).</returns>
		/// <exception cref="InvalidOperationException">There is no unit on the tile.</exception>
		internal bool LoadUnit(Point tile, string type, int life)
		{
			CheckTile(tile);
			CheckUnit(type, life);
			if (!_units.TryGetValue(tile, out var carrier))
				throw new InvalidOperationException($"There is no unit at {tile} to carry a {type}.");
			if (!_cargo.TryGetValue(tile, out var cargo))
				_cargo[tile] = cargo = new List<PlacedUnit>();
			cargo.Add(new PlacedUnit(type, carrier.Owner, life));
			return Changed();
		}

		/// <summary>
		/// Whether a unit of <paramref name="type"/> could be put aboard the unit on a
		/// tile, after the units already aboard, by the game's own rule
		/// (<see cref="Unit.CanBoard"/>): <see cref="BoardCheck.NotCarried"/> when there
		/// is no unit there or it doesn't carry that type, <see cref="BoardCheck.NoRoom"/>
		/// when it is too full.
		/// </summary>
		internal BoardCheck CanLoad(Point tile, string type)
		{
			CheckTile(tile);
			if (!_catalog.IsKnown(type))
				throw new ArgumentException("Unknown unit type: " + type, nameof(type));
			if (!_units.TryGetValue(tile, out var placed))
				return BoardCheck.NotCarried;

			// Throwaway game units, only to apply the rule
			var player = new Player(placed.Owner, 1);
			var carrier = _catalog.Create(placed.Type, player, Point.Zero);
			foreach (var aboard in CargoAt(tile))
			{
				var unit = _catalog.Create(aboard.Type, player, Point.Zero);
				if (unit.CanBoard(carrier) == BoardCheck.Allowed)
					unit.Board(carrier);
			}
			return _catalog.Create(type, player, Point.Zero).CanBoard(carrier);
		}

		/// <summary>
		/// Removes what is on top of a tile: the last unit aboard its unit if there is
		/// one, otherwise its unit, otherwise its building. So a loaded carrier is
		/// emptied one unit at a time before it goes. Terrain stays (paint over it instead).
		/// </summary>
		/// <returns>Whether anything changed.</returns>
		public bool Erase(Point tile)
		{
			CheckTile(tile);
			if (RemoveLastAboard(tile) || _units.Remove(tile) || _buildings.Remove(tile))
				return Changed();
			return false;
		}

		/// <summary>Removes the last unit aboard the unit on a tile, if there is one.</summary>
		private bool RemoveLastAboard(Point tile)
		{
			if (!_cargo.TryGetValue(tile, out var cargo))
				return false;
			cargo.RemoveAt(cargo.Count - 1);
			if (cargo.Count == 0)
				_cargo.Remove(tile);
			return true;
		}

		/// <summary>Removes the unit on a tile and the units aboard it.</summary>
		private bool RemoveUnit(Point tile)
		{
			_cargo.Remove(tile);
			return _units.Remove(tile);
		}

		/// <summary>The number of units on the given tiles, counting the units aboard them.</summary>
		private int CountUnits(Func<Point, PlacedUnit, bool> where) =>
			_units.Where(u => where(u.Key, u.Value)).Sum(u => 1 + CargoAt(u.Key).Count);

		/// <summary>
		/// Renames the map, after trimming spaces. The name is both the title and the
		/// file name, so it must pass <see cref="GamePaths.IsValidMapName"/>. A change
		/// of case alone counts as a change.
		/// </summary>
		/// <returns>Whether anything changed.</returns>
		/// <exception cref="ArgumentException">The name is not a valid map name.</exception>
		public bool Rename(string name)
		{
			var trimmed = name?.Trim();
			if (!GamePaths.IsValidMapName(trimmed))
				throw new ArgumentException("Invalid map name: " + name, nameof(name));
			if (trimmed == Name)
				return false;
			Name = trimmed;
			return Changed();
		}

		/// <summary>
		/// Gives the map its file name as title, when they differ (a hand-edited file):
		/// players see the file name, and the editor saves under the title, so otherwise
		/// saving would rename the file. Does nothing when the file name isn't a valid
		/// map name.
		/// </summary>
		/// <returns>Whether the title changed, which counts as an unsaved change.</returns>
		public bool UseFileNameAsTitle(string fileName) => GamePaths.IsValidMapName(fileName) && Rename(fileName);

		/// <summary>
		/// What resizing to <paramref name="width"/> x <paramref name="height"/> would
		/// remove (everything placed outside the new size), so the editor can warn first.
		/// </summary>
		/// <returns>The number of units removed, counting the units aboard them, and of buildings removed.</returns>
		public (int Units, int Buildings) RemovedByResize(int width, int height) =>
			(CountUnits((t, _) => t.X >= width || t.Y >= height), _buildings.Keys.Count(t => t.X >= width || t.Y >= height));

		/// <summary>
		/// Resizes the map, keeping its top-left corner: rows and columns are added
		/// or removed at the bottom and right. New tiles are plains; buildings and
		/// units outside the new size are removed.
		/// </summary>
		/// <returns>Whether anything changed.</returns>
		public bool Resize(int width, int height)
		{
			if (width < MinSize || width > MaxWidth)
				throw new ArgumentOutOfRangeException(nameof(width));
			if (height < MinSize || height > MaxHeight)
				throw new ArgumentOutOfRangeException(nameof(height));
			if (width == Width && height == Height)
				return false;

			var terrain = new int[height, width];
			for (var y = 0; y < Math.Min(height, Height); ++y)
				for (var x = 0; x < Math.Min(width, Width); ++x)
					terrain[y, x] = _terrain[y, x];
			_terrain = terrain;

			var inside = new Rectangle(0, 0, width, height);
			foreach (var tile in _units.Keys.Where(t => !inside.Contains(t)).ToList())
				RemoveUnit(tile);
			foreach (var tile in _buildings.Keys.Where(t => !inside.Contains(t)).ToList())
				_buildings.Remove(tile);
			return Changed();
		}

		/// <summary>
		/// What lowering the player count to <paramref name="count"/> would remove,
		/// so the editor can warn first.
		/// </summary>
		/// <returns>The number of units removed, counting the units aboard them, and of buildings that lose their owner.</returns>
		public (int Units, int Buildings) RemovedWithPlayerCount(int count) =>
			(CountUnits((_, u) => u.Owner > count), _buildings.Values.Count(b => b.Owner > count));

		/// <summary>
		/// Sets the number of players, from 1 to <see cref="MaxPlayers"/>. New players
		/// get the first colour no one uses. Removed players lose their units; their
		/// buildings become neutral, except headquarters, which are removed (a
		/// headquarters must have an owner).
		/// </summary>
		/// <returns>Whether anything changed.</returns>
		public bool SetPlayerCount(int count)
		{
			if (count < 1 || count > MaxPlayers)
				throw new ArgumentOutOfRangeException(nameof(count));
			if (count == PlayerCount)
				return false;

			while (_colours.Count < count)
				_colours.Add(Enumerable.Range(1, ColourCount).First(c => !_colours.Contains(c)));
			if (_colours.Count > count)
			{
				_colours.RemoveRange(count, _colours.Count - count);
				foreach (var tile in _units.Where(u => u.Value.Owner > count).Select(u => u.Key).ToList())
					RemoveUnit(tile);
				foreach (var building in _buildings.Where(b => b.Value.Owner > count).ToList())
				{
					if (building.Value.Type == BuildingType.Headquarter)
						_buildings.Remove(building.Key);
					else
						_buildings[building.Key] = building.Value with { Owner = 0 };
				}
			}
			return Changed();
		}

		/// <summary>
		/// Sets a player's colour, from 1 to <see cref="ColourCount"/>. If another
		/// player has that colour, the two swap, so colours stay unique.
		/// </summary>
		/// <returns>Whether anything changed.</returns>
		public bool SetPlayerColour(int player, int colour)
		{
			CheckOwner(player, false);
			if (colour < 1 || colour > ColourCount)
				throw new ArgumentOutOfRangeException(nameof(colour));
			var current = _colours[player - 1];
			if (current == colour)
				return false;

			var other = _colours.IndexOf(colour);
			if (other >= 0)
				_colours[other] = current;
			_colours[player - 1] = colour;
			return Changed();
		}

		/// <summary>Whether players can buy units of this type on this map (#128).</summary>
		public bool IsAllowed(string type) => _catalog.IsAllowed(type);

		/// <summary>
		/// Sets whether players can buy units of this type. Units already placed stay; leaving
		/// none to buy is left to <see cref="MapChecks"/>.
		/// </summary>
		/// <returns>Whether anything changed.</returns>
		public bool SetAllowed(string type, bool allowed)
		{
			if (!_catalog.IsKnown(type))
				throw new ArgumentException("Unknown unit type: " + type, nameof(type));
			if (IsAllowed(type) == allowed)
				return false;
			_catalog = _catalog.AllowingOnly(UnitTypes.Where(t => t == type ? allowed : IsAllowed(t)));
			return Changed();
		}

		/// <summary>
		/// A playable <see cref="Map"/> with the document's contents, for drawing it
		/// in the editor. Unlike reading back <see cref="ToLines"/>, this works whatever
		/// the name is, and whatever <see cref="MapChecks"/> finds: units that can't
		/// board their carrier are left out.
		/// </summary>
		/// <param name="terrainTypes">The terrain table the document's terrain indexes refer to.</param>
		/// <param name="createPlayer">Creates a player from its zero-based index and its colour.</param>
		public Map ToMap(Terrain[] terrainTypes, Func<int, int, Player> createPlayer)
		{
			var players = _colours.Select((colour, index) => createPlayer(index, colour)).ToArray();
			var terrains = new Terrain[Height, Width];
			for (var y = 0; y < Height; ++y)
				for (var x = 0; x < Width; ++x)
					terrains[y, x] = terrainTypes[_terrain[y, x]];

			var buildings = new Building[Height, Width];
			foreach (var b in _buildings)
				buildings[b.Key.Y, b.Key.X] = new Building(
					b.Value.Type,
					b.Value.Owner == 0 ? null : players[b.Value.Owner - 1],
					b.Key);

			var units = new List<Unit>();
			foreach (var u in InRowOrder(_units))
			{
				var unit = CreateUnit(u.Value, players, u.Key);
				units.Add(unit);
				foreach (var aboard in CargoAt(u.Key))
				{
					var cargo = CreateUnit(aboard, players, u.Key);
					if (cargo.CanBoard(unit) == BoardCheck.Allowed)
						cargo.BoardAtStart(unit);
					else
						cargo.Player.Units.Remove(cargo);
				}
			}
			return Map.FromParts(Name, players, terrains, buildings, units, _catalog);
		}

		private Unit CreateUnit(PlacedUnit placed, Player[] players, Point tile)
		{
			var unit = _catalog.Create(placed.Type, players[placed.Owner - 1], tile);
			unit.Life = placed.Life * 10;
			return unit;
		}

		/// <summary>
		/// The map as map-file lines, in the format documented on <see cref="Map"/>,
		/// with section comments. Buildings and units are listed row by row.
		/// </summary>
		public IReadOnlyList<string> ToLines()
		{
			var lines = new List<string>
			{
				"# General information",
				"",
				Name,
				Width.ToString(CultureInfo.InvariantCulture),
				Height.ToString(CultureInfo.InvariantCulture),
			};
			for (var slot = 0; slot < MaxPlayers; ++slot)
				lines.Add(slot < _colours.Count ? _colours[slot].ToString(CultureInfo.InvariantCulture) : "0");

			lines.Add("");
			lines.Add("# Terrain");
			lines.Add("");
			for (var y = 0; y < Height; ++y)
			{
				var row = new StringBuilder(Width);
				for (var x = 0; x < Width; ++x)
					row.Append(TerrainCode(_terrain[y, x]));
				lines.Add(row.ToString());
			}

			lines.Add("");
			lines.Add("# Buildings (y,x,player,type)");
			lines.Add("");
			lines.AddRange(InRowOrder(_buildings).Select(b => Invariant($"{b.Key.Y},{b.Key.X},{b.Value.Owner},{(int)b.Value.Type}")));

			lines.Add("");
			lines.Add("# Units (y,x,player,type,life), each followed by the units aboard it (same, then ," + Map.AboardField + ")");
			lines.Add("");
			foreach (var u in InRowOrder(_units))
			{
				lines.Add(UnitLine(u.Key, u.Value));
				lines.AddRange(CargoAt(u.Key).Select(aboard => UnitLine(u.Key, aboard) + "," + Map.AboardField));
			}

			// Left out when everything is allowed, so units added to the game later are too.
			if (!_catalog.AllowsEverything)
			{
				lines.Add("");
				lines.Add("# The only units that can be bought");
				lines.Add("");
				lines.Add(Map.AllowedPrefix + string.Join(Map.AllowedSeparator, _catalog.AllowedTypes));
			}
			return lines;
		}

		private static string UnitLine(Point tile, PlacedUnit unit) =>
			Invariant($"{tile.Y},{tile.X},{unit.Owner},{unit.Type},{unit.Life}");

		/// <summary>The character for a terrain index in map files: 0-9, then a-z.</summary>
		internal static char TerrainCode(int terrain) => terrain < 10 ? (char)('0' + terrain) : (char)('a' + terrain - 10);

		private static IEnumerable<KeyValuePair<Point, T>> InRowOrder<T>(Dictionary<Point, T> items) =>
			items.OrderBy(i => i.Key.Y).ThenBy(i => i.Key.X);

		private static string Invariant(FormattableString text) => FormattableString.Invariant(text);

		/// <summary>Records that the document was saved.</summary>
		public void MarkSaved() => HasUnsavedChanges = false;

		private bool Changed()
		{
			HasUnsavedChanges = true;
			return true;
		}

		private void CheckTile(Point tile)
		{
			if (!Contains(tile))
				throw new ArgumentOutOfRangeException(nameof(tile), tile, "The tile is outside the map.");
		}

		private void CheckUnit(string type, int life)
		{
			if (!_catalog.IsKnown(type))
				throw new ArgumentException("Unknown unit type: " + type, nameof(type));
			if (life < MinLife || life > MaxLife)
				throw new ArgumentOutOfRangeException(nameof(life));
		}

		private void CheckOwner(int owner, bool neutralAllowed)
		{
			if (owner < (neutralAllowed ? 0 : 1) || owner > PlayerCount)
				throw new ArgumentOutOfRangeException(nameof(owner));
		}
	}
}
