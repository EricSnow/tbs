using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class MapChecksTests
	{
		private static readonly Terrain[] TerrainTypes = GameData.CreateTerrains();

		[TestInitialize]
		public void SetUp() => TestData.UseEnglish();

		/// <summary>The two-player test map, with headquarters only for player 1; give player 2 one too.</summary>
		private static MapDocument ValidDocument()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.PlaceBuilding(new Point(3, 0), BuildingType.Headquarter, 2);
			document.PlaceBuilding(new Point(2, 0), BuildingType.Factory, 2);
			return document;
		}

		private static string[] Messages(MapDocument document, MapProblemSeverity severity) =>
			MapChecks.Check(document, TerrainTypes).Where(p => p.Severity == severity).Select(p => p.Message).ToArray();

		[TestMethod]
		public void AValidMap_HasNoProblems()
		{
			Assert.AreEqual(0, MapChecks.Check(ValidDocument(), TerrainTypes).Count);
		}

		[TestMethod]
		public void EachPlayer_NeedsOneHeadquarters()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			Assert.IsTrue(Messages(document, MapProblemSeverity.Error).Contains("Player 2 has no headquarters."));

			document = ValidDocument();
			document.PlaceBuilding(new Point(1, 1), BuildingType.Headquarter, 2);
			CollectionAssert.AreEqual(new[] { "Player 2 has 2 headquarters; only one is allowed." }, Messages(document, MapProblemSeverity.Error));
		}

		[TestMethod]
		public void Headquarters_NeedAnOwner()
		{
			var document = ValidDocument();
			document.PlaceBuilding(new Point(1, 1), BuildingType.Headquarter, 0);

			CollectionAssert.AreEqual(new[] { "The headquarters at column 2, row 2 has no owner." }, Messages(document, MapProblemSeverity.Error));
		}

		[TestMethod]
		public void Units_MustBeOnTerrainTheyCanStandOn()
		{
			var document = ValidDocument();
			document.PlaceUnit(new Point(0, 2), "Tank", 1, 10); // sea

			CollectionAssert.AreEqual(new[] { "Tank at column 1, row 3 cannot stand on Sea." }, Messages(document, MapProblemSeverity.Error));

			document.Erase(new Point(0, 2));
			document.PlaceUnit(new Point(0, 2), "Lander", 1, 10);
			Assert.AreEqual(0, Messages(document, MapProblemSeverity.Error).Length, "ships sail");
		}

		/// <summary>#173.</summary>
		[TestMethod]
		public void ABuildingWhereSomeOfItsUnitsCantStand_IsAWarning()
		{
			var document = ValidDocument();
			document.PaintTerrain(new Point(1, 1), 0); // plains
			document.PlaceBuilding(new Point(1, 1), BuildingType.Port, 1);

			CollectionAssert.AreEqual(new[] { "Port at column 2, row 2: units that cannot stand on Plains can't be built there." },
				Messages(document, MapProblemSeverity.Warning));
			Assert.AreEqual(0, Messages(document, MapProblemSeverity.Error).Length, "the map can still be saved");

			document.PlaceBuilding(new Point(1, 1), BuildingType.Airport, 1);
			Assert.AreEqual(0, Messages(document, MapProblemSeverity.Warning).Length, "aircraft can be anywhere");
		}

		[TestMethod]
		public void UnitsAboard_MustBeOfATypeTheCarrierCarries()
		{
			var document = ValidDocument();
			document.PlaceUnit(new Point(1, 1), "Rig", 1, 10);
			document.LoadUnit(new Point(1, 1), "Infantry", 10);
			document.LoadUnit(new Point(1, 1), "Mech", 10);
			Assert.AreEqual(0, MapChecks.Check(document, TerrainTypes).Count, "a Rig carries both");

			document.LoadUnit(new Point(1, 1), "Tank", 10);
			document.LoadUnit(new Point(1, 1), "Tank", 10);

			CollectionAssert.AreEqual(new[] { "Rig at column 2, row 2 cannot carry Tank." }, Messages(document, MapProblemSeverity.Error), "once per type");
		}

		[TestMethod]
		public void UnitsAboard_MustFitInTheCarriersRoom()
		{
			var document = ValidDocument();
			document.PlaceUnit(new Point(1, 1), "Rig", 1, 10);
			for (var i = 0; i < 4; ++i)
				document.LoadUnit(new Point(1, 1), "Infantry", 10);
			Assert.AreEqual(0, MapChecks.Check(document, TerrainTypes).Count, "room for 4");

			document.LoadUnit(new Point(1, 1), "Mech", 10);

			CollectionAssert.AreEqual(new[] { "Rig at column 2, row 2 has more units aboard than it has room for." }, Messages(document, MapProblemSeverity.Error));
		}

		[TestMethod]
		public void TheName_MustBeReadableFromTheFile()
		{
			// A blank name line, or a name line that only looks like a comment once trimmed.
			Assert.IsTrue(Messages(Named("   "), MapProblemSeverity.Error).Contains("The map name must not be empty or start with #."));
			Assert.IsTrue(Messages(Named("  # comment"), MapProblemSeverity.Error).Contains("The map name must not be empty or start with #."));
			Assert.AreEqual(0, Messages(Named("Island #2"), MapProblemSeverity.Error).Length);
		}

		private static MapDocument Named(string nameLine)
		{
			var lines = MapTests.TwoPlayerMap();
			lines[2] = nameLine;
			var map = Map.Parse("test", lines, TerrainTypes, TestData.Catalog(), (index, version) => new Player(index + 1, version));
			var document = MapDocument.FromMap(map, TerrainTypes);
			document.PlaceBuilding(new Point(3, 0), BuildingType.Headquarter, 2);
			document.PlaceBuilding(new Point(2, 0), BuildingType.Factory, 2);
			return document;
		}

		[TestMethod]
		public void APlayerWithNoUnitsAndNoWayToMakeThem_IsAnError()
		{
			var document = ValidDocument();
			document.Erase(new Point(3, 1)); // player 2's tank
			Assert.AreEqual(0, MapChecks.Check(document, TerrainTypes).Count, "player 2 still has a factory");

			document.PlaceBuilding(new Point(2, 0), BuildingType.City, 2); // factory becomes a city
			CollectionAssert.AreEqual(new[] { "Player 2 has no unit and no way to make one: they would lose at once." }, Messages(document, MapProblemSeverity.Error));

			document.PlaceBuilding(new Point(2, 0), BuildingType.Airport, 2);
			Assert.AreEqual(0, MapChecks.Check(document, TerrainTypes).Count, "an airport will do");
		}

		// ---- Allowed units (#128) ----

		private static void AllowOnly(MapDocument document, params string[] types)
		{
			foreach (var type in document.UnitTypes.ToList())
				document.SetAllowed(type, types.Contains(type));
		}

		[TestMethod]
		public void NoUnitAllowed_IsAnError()
		{
			var document = ValidDocument();
			document.Erase(new Point(3, 1)); // player 2's tank
			AllowOnly(document);

			var problem = MapChecks.Check(document, TerrainTypes).Single();

			Assert.AreEqual(MapProblemSeverity.Error, problem.Severity);
			Assert.AreEqual("At least one unit must be allowed.", problem.Message);
		}

		[TestMethod]
		public void APlayerWhoseBuildingsMakeNothingAllowed_NeedsAUnit()
		{
			var document = ValidDocument();
			AllowOnly(document, "Infantry", "Tank", "Lander");
			Assert.AreEqual(0, MapChecks.Check(document, TerrainTypes).Count);

			AllowOnly(document, "Infantry", "Lander");
			document.Erase(new Point(3, 1)); // player 2's tank
			Assert.AreEqual(0, MapChecks.Check(document, TerrainTypes).Count, "the factory makes Infantry");

			AllowOnly(document, "Lander");
			CollectionAssert.AreEqual(new[] { "Player 2 has no unit and no way to make one: they would lose at once." }, Messages(document, MapProblemSeverity.Error));
		}

		[TestMethod]
		public void NoAllowedUnitThatCaptures_IsAWarning()
		{
			var document = ValidDocument();
			document.Erase(new Point(0, 1)); // player 1's infantry
			document.PlaceUnit(new Point(0, 1), "Tank", 1, 10);
			AllowOnly(document, "Tank");

			CollectionAssert.AreEqual(new[] { "No allowed unit can capture: this map might not be winnable." }, Messages(document, MapProblemSeverity.Warning));
			Assert.AreEqual(0, Messages(document, MapProblemSeverity.Error).Length);
		}

		[TestMethod]
		public void ABuildingThatMakesNothingAllowed_IsAWarningOncePerType()
		{
			var document = ValidDocument();
			document.PlaceBuilding(new Point(1, 1), BuildingType.Airport, 0);
			document.PlaceBuilding(new Point(2, 1), BuildingType.Airport, 0);
			AllowOnly(document, "Infantry", "Tank");

			CollectionAssert.AreEqual(new[] { "Airport: nothing it makes is allowed." }, Messages(document, MapProblemSeverity.Warning),
				"cities and headquarters never make anything");
		}

		[TestMethod]
		public void AUnitOnTheMapOrAboardThatIsntAllowed_IsAWarningOncePerType()
		{
			var document = ValidDocument(); // an Infantry and a Tank
			document.PlaceUnit(new Point(1, 1), "Rig", 1, 10);
			document.LoadUnit(new Point(1, 1), "Mech", 10);
			document.LoadUnit(new Point(1, 1), "Mech", 10);
			AllowOnly(document, "Infantry", "Rig");

			CollectionAssert.AreEqual(
				new[]
				{
					"Mech is on the map but not allowed: players can't buy more.",
					"Tank is on the map but not allowed: players can't buy more.",
				},
				Messages(document, MapProblemSeverity.Warning));
			Assert.AreEqual(0, Messages(document, MapProblemSeverity.Error).Length);
		}
	}
}
