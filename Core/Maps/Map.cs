using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Core.Maps
{
	/// <summary>
	/// A map loaded from a map file in Content/Maps.
	/// </summary>
	/// <remarks>
	/// Map file format (blank lines and lines starting with '#' are ignored):
	/// <code>
	/// name
	/// width
	/// height
	/// player 1 version   (four lines, one per player slot: its colour from 1 to 5, or 0 = slot unused)
	/// ...
	/// terrain rows       (height lines of width characters, see GameData.CreateTerrains)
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
	public class Map
	{
		private const int PlayerSlots = 4;
		private const int HeaderLines = 3 + PlayerSlots;

		/// <summary>The last field of a unit line for a unit aboard the carrier on its tile.</summary>
		internal const string AboardField = "aboard";

		/// <summary>What the line with the units that can be bought starts with (#128).</summary>
		internal const string AllowedPrefix = "allowed:";

		/// <summary>What separates the unit types on that line.</summary>
		internal const char AllowedSeparator = ';';

		/// <summary>
		/// The map's title, read from the file's first line. The map editor keeps it the
		/// same as the file name, but a hand-edited file may differ.
		/// </summary>
		public string Name { get; private set; }
		/// <summary>Width in tiles.</summary>
		public int Width { get; private set; }
		/// <summary>Height in tiles.</summary>
		public int Height { get; private set; }
		/// <summary>The players, in turn order.</summary>
		public Player[] Players { get; private set; }
		/// <summary>Terrain of each tile, indexed [y, x].</summary>
		public Terrain[,] Terrains { get; private set; }
		/// <summary>Building on each tile, or null, indexed [y, x].</summary>
		public Building[,] Buildings { get; private set; }
		/// <summary>Every unit on the map.</summary>
		public List<Unit> Units { get; private set; }

		/// <summary>The unit types the map is played with, and which of them can be bought.</summary>
		public UnitCatalog Catalog { get; private set; }

		/// <summary>
		/// Builds a map from data already checked by the caller (the map editor's
		/// <see cref="MapDocument.ToMap"/>).
		/// </summary>
		internal static Map FromParts(string name, Player[] players, Terrain[,] terrains, Building[,] buildings, List<Unit> units, UnitCatalog catalog) =>
			new Map
			{
				Name = name,
				Width = terrains.GetLength(1),
				Height = terrains.GetLength(0),
				Players = players,
				Terrains = terrains,
				Buildings = buildings,
				Units = units,
				Catalog = catalog,
			};

		/// <summary>
		/// Reads a map from the lines of a map file. Use <see cref="MapStore.Load"/> to
		/// load a map by name.
		/// </summary>
		/// <param name="mapName">The map name, used in error messages.</param>
		/// <param name="fileLines">Every line of the map file.</param>
		/// <param name="terrainTypes">The terrain table from <see cref="GameData.CreateTerrains"/>.</param>
		/// <param name="catalog">The unit types the map's units are created from.</param>
		/// <param name="createPlayer">Creates a player from its zero-based slot index and its version (colour).</param>
		/// <exception cref="InvalidDataException">The lines are not a valid map.</exception>
		internal static Map Parse(string mapName, IEnumerable<string> fileLines, Terrain[] terrainTypes, UnitCatalog catalog, Func<int, int, Player> createPlayer)
		{
			var lines = fileLines
				.Where(l => l.Length != 0 && !l.StartsWith("#"))
				.ToList();

			try
			{
				return Parse(lines, terrainTypes, catalog, createPlayer);
			}
			catch (Exception e) when (e is FormatException || e is OverflowException
				|| e is IndexOutOfRangeException || e is ArgumentOutOfRangeException)
			{
				throw new InvalidDataException(string.Format(Strings.MapError_Invalid, mapName, e.Message), e);
			}
		}

		private static Map Parse(List<string> lines, Terrain[] terrainTypes, UnitCatalog catalog, Func<int, int, Player> createPlayer)
		{
			if (lines.Count < HeaderLines)
				throw new InvalidDataException(Strings.MapError_HeaderIncomplete);

			var map = new Map
			{
				Name = lines[0].Trim(),
				Width = ParseInt(lines[1]),
				Height = ParseInt(lines[2]),
				Catalog = catalog,
			};
			if (map.Width <= 0 || map.Height <= 0)
				throw new InvalidDataException(Strings.MapError_SizeNotPositive);
			if (lines.Count < HeaderLines + map.Height)
				throw new InvalidDataException(Strings.MapError_TooFewRows);

			// Players
			var versions = lines.GetRange(3, PlayerSlots).Where(l => !l.StartsWith("0")).ToArray();
			if (versions.Length == 0)
				throw new InvalidDataException(Strings.MapError_NoPlayers);
			map.Players = new Player[versions.Length];
			for (var i = 0; i < versions.Length; ++i)
			{
				var colour = ParseInt(versions[i]);
				if (colour < 1 || colour > MapDocument.ColourCount)
					throw new InvalidDataException(string.Format(Strings.MapError_UnknownColour, i + 1, colour, MapDocument.ColourCount));
				map.Players[i] = createPlayer(i, colour);
			}

			// Terrain
			map.Terrains = new Terrain[map.Height, map.Width];
			for (var y = 0; y < map.Height; ++y)
			{
				var row = lines[HeaderLines + y].Trim();
				if (row.Length < map.Width)
					throw new InvalidDataException(string.Format(Strings.MapError_RowTooShort, y + 1));
				for (var x = 0; x < map.Width; ++x)
				{
					var c = row[x];
					var type = c >= '0' && c <= '9' ? c - '0' : c - 'a' + 10;
					if (type < 0 || type >= terrainTypes.Length)
						throw new InvalidDataException(string.Format(Strings.MapError_UnknownTerrain, c, y + 1));
					map.Terrains[y, x] = terrainTypes[type];
				}
			}

			// Buildings and units
			map.Buildings = new Building[map.Height, map.Width];
			map.Units = new List<Unit>();
			var aboard = new List<(Unit Unit, string Line)>();
			foreach (var line in lines.Skip(HeaderLines + map.Height))
			{
				if (line.StartsWith(AllowedPrefix, StringComparison.Ordinal))
				{
					map.Catalog = ParseAllowed(line, catalog);
					continue;
				}

				var data = line.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
				var isAboard = data.Length == 6 && data[5].Trim() == AboardField;
				if (data.Length != 4 && data.Length != 5 && !isAboard)
					continue;

				var y = ParseInt(data[0]);
				var x = ParseInt(data[1]);
				var p = ParseInt(data[2]);
				if (x < 0 || y < 0 || x >= map.Width || y >= map.Height)
					throw new InvalidDataException(string.Format(Strings.MapError_EntityOutside, line));
				if (p < 0 || p > map.Players.Length)
					throw new InvalidDataException(string.Format(Strings.MapError_UnknownPlayer, line));

				if (data.Length >= 5)
				{
					if (p == 0)
						throw new InvalidDataException(string.Format(Strings.MapError_UnitNoOwner, line));
					var unit = catalog.Create(data[3], map.Players[p - 1], new Point(x, y));
					if (unit == null)
						throw new InvalidDataException(string.Format(Strings.MapError_UnknownUnit, data[3]));
					var life = ParseInt(data[4]);
					if (life < MapDocument.MinLife || life > MapDocument.MaxLife)
						throw new InvalidDataException(string.Format(Strings.MapError_LifeOutOfRange, line, MapDocument.MinLife, MapDocument.MaxLife));
					unit.Life = life * 10;
					if (isAboard)
						aboard.Add((unit, line));
					else if (map.Units.Any(u => u.Position == unit.Position))
						throw new InvalidDataException(string.Format(Strings.MapError_TwoUnits, line));
					else
						map.Units.Add(unit);
				}
				else
				{
					var type = ParseInt(data[3]);
					if (type < 0 || type >= GameData.BuildingTypes.Length)
						throw new InvalidDataException(string.Format(Strings.MapError_UnknownBuilding, line));
					if (map.Buildings[y, x] != null)
						throw new InvalidDataException(string.Format(Strings.MapError_TwoBuildings, line));
					map.Buildings[y, x] = new Building((BuildingType)type, p == 0 ? null : map.Players[p - 1], new Point(x, y));
				}
			}

			// Units aboard, once every carrier is on the map
			foreach (var (unit, line) in aboard)
			{
				var carrier = map.Units.FirstOrDefault(u => u.Position == unit.Position);
				if (carrier == null)
					throw new InvalidDataException(string.Format(Strings.MapError_NoCarrier, line));
				if (unit.CanBoard(carrier) != BoardCheck.Allowed)
					throw new InvalidDataException(string.Format(Strings.MapError_CannotBoard, line, DisplayNames.Unit(carrier.Type)));
				unit.BoardAtStart(carrier);
			}

			return map;
		}

		private static UnitCatalog ParseAllowed(string line, UnitCatalog catalog)
		{
			var types = line.Substring(AllowedPrefix.Length)
				.Split(AllowedSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			var unknown = types.FirstOrDefault(t => !catalog.IsKnown(t));
			if (unknown != null)
				throw new InvalidDataException(string.Format(Strings.MapError_UnknownUnit, unknown));
			return catalog.AllowingOnly(types);
		}

		private static int ParseInt(string s)
		{
			return int.Parse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture);
		}
	}
}
