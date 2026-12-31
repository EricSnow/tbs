using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using StbImageSharp;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;
using TBS.UI.Rendering;

// The UI culture is process-wide, so run tests one at a time.
[assembly: DoNotParallelize]

namespace TBS.Tests
{
	[TestClass]
	public static class AssemblySetup
	{
		[AssemblyInitialize]
		public static void Initialize(TestContext context)
		{
			TestData.UseEnglish();
		}
	}

	/// <summary>
	/// Game data files copied next to the tests (see TBS.Tests.csproj).
	/// </summary>
	internal static class TestData
	{
		public static string Directory => Path.Combine(AppContext.BaseDirectory, "TestData");
		public static string UnitsFile => Path.Combine(Directory, "Units.json");
		public static string DamageChartFile => Path.Combine(Directory, "DamageChart.json");
		public static string RanksFile => Path.Combine(Directory, "Ranks.json");
		public static string MapsDirectory => Path.Combine(Directory, "Maps");
		public static string LocalizationDirectory => Path.Combine(Directory, "Localization");
		public static string AIDirectory => Path.Combine(Directory, "AI");
		public static string ArtDirectory => Path.Combine(Directory, "Art");
		public static string LoggingConfigFile => Path.Combine(Directory, "logging.json");

		/// <summary>The units in Units.json, to look at or to change for a catalogue (see <see cref="CatalogWith"/>).</summary>
		public static JsonObject UnitsJson() => Json(UnitsFile);

		public static JsonObject DamageChartJson() => Json(DamageChartFile);

		private static JsonObject Json(string file) =>
			JsonNode.Parse(File.ReadAllText(file), null, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }).AsObject();

		/// <summary>A new catalogue of the units in Units.json, DamageChart.json and Ranks.json.</summary>
		public static UnitCatalog Catalog() => UnitCatalog.Parse(File.ReadAllText(UnitsFile), File.ReadAllText(DamageChartFile), File.ReadAllText(RanksFile));

		/// <summary>A new catalogue of other units, with the damage chart in DamageChart.json and the ranks in Ranks.json.</summary>
		public static UnitCatalog CatalogWith(JsonObject units) => UnitCatalog.Parse(units.ToJsonString(), File.ReadAllText(DamageChartFile), File.ReadAllText(RanksFile));

		/// <summary>A new catalogue of the units in Units.json and DamageChart.json, with other ranks (#210).</summary>
		public static UnitCatalog CatalogWithRanks(string ranks) => UnitCatalog.Parse(File.ReadAllText(UnitsFile), File.ReadAllText(DamageChartFile), ranks);

		/// <summary>A new catalogue of the units in Units.json, with one unit type at another price.</summary>
		public static UnitCatalog CatalogWithPrice(string type, int price)
		{
			var units = UnitsJson();
			units[type]["price"] = price;
			return CatalogWith(units);
		}

		/// <summary>The list of pictures the game ships with.</summary>
		public static ArtManifest Art() => ArtManifest.Parse(File.ReadAllText(Path.Combine(Directory, "art.json")));

		/// <summary>One of those pictures' files.</summary>
		public static string ArtFile(ArtPicture picture) => Path.Combine(ArtDirectory, picture.FileName.Replace('/', Path.DirectorySeparatorChar));

		/// <summary>One of those pictures as the game loads it: red, green, blue and alpha of each pixel.</summary>
		public static byte[] ArtBytes(ArtPicture picture)
		{
			var pixels = ImageResult.FromMemory(File.ReadAllBytes(ArtFile(picture)), ColorComponents.RedGreenBlueAlpha).Data;
			ArtPixels.Prepare(pixels);
			return pixels;
		}

		/// <summary>The start of a PNG file, which has its size.</summary>
		public static byte[] PngHeader(int width, int height) => new byte[]
		{
			0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52,
			0, 0, (byte)(width >> 8), (byte)width, 0, 0, (byte)(height >> 8), (byte)height
		};

		/// <summary>Unit types defined in Units.json.</summary>
		public static IReadOnlyList<string> UnitTypes() => UnitsJson().Select(u => u.Key).ToList();

		public static void UseEnglish()
		{
			var english = CultureInfo.GetCultureInfo("en");
			CultureInfo.DefaultThreadCurrentUICulture = english;
			CultureInfo.CurrentUICulture = english;
		}
	}

	/// <summary>
	/// Builds small game boards for tests: plains everywhere unless changed.
	/// </summary>
	internal sealed class Board
	{
		public Board(int width, int height, params Player[] players)
		{
			TerrainTypes = GameData.CreateTerrains();
			Players = players;
			Terrains = new Terrain[height, width];
			Buildings = new Building[height, width];
			Units = new List<Unit>();
			for (var y = 0; y < height; ++y)
				for (var x = 0; x < width; ++x)
					Terrains[y, x] = TerrainOf("Plains");
		}

		public Terrain[] TerrainTypes { get; }
		public Player[] Players { get; }
		public Terrain[,] Terrains { get; }
		public Building[,] Buildings { get; }
		public List<Unit> Units { get; }
		/// <summary>The board's terrain, buildings and units together, as the rules take them.</summary>
		public Battlefield Battlefield => new Battlefield(Terrains, Buildings, Units);
		/// <summary>The unit types the board's units and session use; Units.json unless set.</summary>
		public UnitCatalog Catalog { get; init; } = TestData.Catalog();

		public Terrain TerrainOf(string type) => TerrainTypes.Single(t => t.Type == type);

		public Board Set(int x, int y, string terrain)
		{
			Terrains[y, x] = TerrainOf(terrain);
			return this;
		}

		public Unit AddUnit(string type, Player player, int x, int y)
		{
			var unit = Catalog.Create(type, player, new Point(x, y));
			Units.Add(unit);
			return unit;
		}

		/// <summary>Adds a building. A port gets terrain that ships and other units can enter, as on the bundled maps.</summary>
		public Building AddBuilding(BuildingType type, Player player, int x, int y)
		{
			if (type == BuildingType.Port)
				Set(x, y, "BridgeSea");
			var building = new Building(type, player, new Point(x, y));
			Buildings[y, x] = building;
			return building;
		}

		public GameSession Session() => new GameSession(Players, Terrains, Buildings, Units, Catalog);
	}
}
