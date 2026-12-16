using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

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
		public static string UnitsFile => Path.Combine(Directory, "Units.xml");
		public static string DamageChartFile => Path.Combine(Directory, "DamageChart.xml");
		public static string MapsDirectory => Path.Combine(Directory, "Maps");
		public static string LocalizationDirectory => Path.Combine(Directory, "Localization");
		public static string AIDirectory => Path.Combine(Directory, "AI");
		public static string LoggingConfigFile => Path.Combine(Directory, "logging.json");

		/// <summary>Reads the data files as the game does: with comments and trailing commas.</summary>
		public static JsonDocumentOptions JsonOptions => new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

		public static XDocument UnitsXml() => XDocument.Load(UnitsFile);

		public static XDocument DamageChartXml() => XDocument.Load(DamageChartFile);

		/// <summary>A new catalogue of the units in Units.xml and DamageChart.xml.</summary>
		public static UnitCatalog Catalog() => UnitCatalog.FromXml(UnitsXml(), DamageChartXml());

		/// <summary>A new catalogue of the units in Units.xml, with one unit type at another price.</summary>
		public static UnitCatalog CatalogWithPrice(string type, int price)
		{
			var units = UnitsXml();
			units.Root.Elements().Single(e => e.Attribute("Name").Value == type).SetAttributeValue("Price", price);
			return UnitCatalog.FromXml(units, DamageChartXml());
		}

		/// <summary>Unit types defined in Units.xml.</summary>
		public static IReadOnlyList<string> UnitTypes() =>
			UnitsXml().Root.Elements().Select(e => e.Attribute("Name").Value).ToList();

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
		/// <summary>The unit types the board's units and session use; Units.xml unless set.</summary>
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

		public Building AddBuilding(BuildingType type, Player player, int x, int y)
		{
			var building = new Building(type, player, new Point(x, y));
			Buildings[y, x] = building;
			return building;
		}

		public GameSession Session() => new GameSession(Players, Terrains, Buildings, Units, Catalog);
	}
}
