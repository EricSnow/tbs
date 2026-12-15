using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class MapDocumentTests
	{
		private static readonly Terrain[] TerrainTypes = GameData.CreateTerrains();

		/// <summary>The 4x3 two-player map from <see cref="MapTests.TwoPlayerMap"/>.</summary>
		internal static MapDocument TwoPlayerDocument()
		{
			var map = Map.Parse("test", MapTests.TwoPlayerMap(), TerrainTypes, TestData.Catalog(), (index, version) => new Player(index + 1, version));
			return MapDocument.FromMap(map, TerrainTypes);
		}

		[TestMethod]
		public void FromMap_CopiesEverything()
		{
			var document = TwoPlayerDocument();

			Assert.AreEqual("Test map", document.Name);
			Assert.AreEqual(4, document.Width);
			Assert.AreEqual(3, document.Height);
			CollectionAssert.AreEqual(new[] { 1, 2 }, document.PlayerColours.ToArray());
			Assert.AreEqual(2, document.PlayerCount);

			// Row "6bdc": Sea, Rough Sea, Reef, Mist
			Assert.AreEqual(6, document.TerrainAt(new Point(0, 2)));
			Assert.AreEqual(11, document.TerrainAt(new Point(1, 2)));
			Assert.AreEqual(13, document.TerrainAt(new Point(2, 2)));
			Assert.AreEqual(1, document.TerrainAt(new Point(1, 0)), "road");

			Assert.AreEqual(3, document.Buildings.Count);
			Assert.AreEqual(new PlacedBuilding(BuildingType.Headquarter, 1), document.BuildingAt(new Point(0, 0)));
			Assert.AreEqual(new PlacedBuilding(BuildingType.City, 0), document.BuildingAt(new Point(0, 2)), "neutral city");
			Assert.AreEqual(new PlacedBuilding(BuildingType.Factory, 2), document.BuildingAt(new Point(3, 0)));

			Assert.AreEqual(2, document.Units.Count);
			Assert.AreEqual(new PlacedUnit("Infantry", 1, 10), document.UnitAt(new Point(0, 1)));
			Assert.AreEqual(new PlacedUnit("Tank", 2, 7), document.UnitAt(new Point(3, 1)));
			Assert.IsNull(document.UnitAt(new Point(1, 1)));
			Assert.IsNull(document.BuildingAt(new Point(1, 1)));

			Assert.IsFalse(document.HasUnsavedChanges);
		}

		[TestMethod]
		public void FromMap_RoundsPartialHealthUp()
		{
			var map = Map.Parse("test", MapTests.TwoPlayerMap(), TerrainTypes, TestData.Catalog(), (index, version) => new Player(index + 1, version));
			map.Units[1].Life = 61;

			Assert.AreEqual(7, MapDocument.FromMap(map, TerrainTypes).UnitAt(new Point(3, 1)).Value.Life);
		}

		[TestMethod]
		public void FromMap_NeedsTheSameTerrainTable()
		{
			var map = Map.Parse("test", MapTests.TwoPlayerMap(), TerrainTypes, TestData.Catalog(), (index, version) => new Player(index + 1, version));

			Assert.ThrowsExactly<ArgumentException>(() => MapDocument.FromMap(map, GameData.CreateTerrains()));
		}

		private static MapDocument Reload(MapDocument document)
		{
			var map = Map.Parse("reloaded", document.ToLines(), TerrainTypes, TestData.Catalog(), (index, version) => new Player(index + 1, version));
			return MapDocument.FromMap(map, TerrainTypes);
		}

		[TestMethod]
		public void ToLines_WritesTheMapFileFormat()
		{
			var document = TwoPlayerDocument();

			CollectionAssert.AreEqual(new[]
			{
				"# General information",
				"",
				"Test map",
				"4",
				"3",
				"1",
				"2",
				"0",
				"0",
				"",
				"# Terrain",
				"",
				"0110",
				"0230",
				"6bdc",
				"",
				"# Buildings (y,x,player,type)",
				"",
				"0,0,1,0",
				"0,3,2,2",
				"2,0,0,1",
				"",
				"# Units (y,x,player,type,life), each followed by the units aboard it (same, then ,aboard)",
				"",
				"1,0,1,Infantry,10",
				"1,3,2,Tank,7",
			}, document.ToLines().ToArray());
		}

		[TestMethod]
		public void ToLines_RoundTripsAnEditedMap()
		{
			var document = TwoPlayerDocument();
			document.PaintTerrain(new Point(1, 1), 13);
			document.PlaceBuilding(new Point(2, 1), BuildingType.Airport, 0);
			document.PlaceUnit(new Point(2, 0), "Mech", 2, 3);
			document.Erase(new Point(0, 1));

			var copy = Reload(document);

			CollectionAssert.AreEqual(document.ToLines().ToArray(), copy.ToLines().ToArray());
			Assert.AreEqual(13, copy.TerrainAt(new Point(1, 1)));
			Assert.AreEqual(new PlacedUnit("Mech", 2, 3), copy.UnitAt(new Point(2, 0)));
			Assert.IsNull(copy.UnitAt(new Point(0, 1)));
		}

		[TestMethod]
		public void ToLines_RoundTripsEveryBundledMap()
		{
			var files = Directory.GetFiles(TestData.MapsDirectory, "*.txt");
			Assert.IsTrue(files.Length > 0);
			foreach (var file in files)
			{
				var map = Map.Parse(file, File.ReadAllLines(file), TerrainTypes, TestData.Catalog(), (index, version) => new Player(index + 1, version));
				var document = MapDocument.FromMap(map, TerrainTypes);

				var copy = Reload(document);

				CollectionAssert.AreEqual(document.ToLines().ToArray(), copy.ToLines().ToArray(), file);
				Assert.AreEqual(map.Units.Count, copy.Units.Count, file);
			}
		}

		[TestMethod]
		public void UnitCatalogue_GoesFromTheMapToTheDocumentAndBack()
		{
			var catalog = TestData.Catalog();
			var map = Map.Parse("test", MapTests.TwoPlayerMap(), TerrainTypes, catalog, (index, version) => new Player(index + 1, version));

			var document = MapDocument.FromMap(map, TerrainTypes);
			var copy = document.ToMap(TerrainTypes, (index, colour) => new Player(index + 1, colour));

			Assert.AreSame(catalog, map.Catalog);
			Assert.AreSame(catalog, document.Catalog);
			Assert.AreSame(catalog, copy.Catalog);
			Assert.IsTrue(copy.Units.All(u => u.Catalog == catalog));
		}

		[TestMethod]
		public void ToMap_BuildsAPlayableMap()
		{
			var document = TwoPlayerDocument();
			document.SetPlayerColour(2, 4);
			document.PlaceUnit(new Point(1, 1), "Mech", 2, 3);

			var map = document.ToMap(TerrainTypes, (index, colour) => new Player(index + 1, colour));

			Assert.AreEqual("Test map", map.Name);
			Assert.AreEqual(4, map.Width);
			Assert.AreEqual(3, map.Height);
			Assert.AreEqual(2, map.Players.Length);
			Assert.AreEqual(4, map.Players[1].Version);
			Assert.AreSame(TerrainTypes[11], map.Terrains[2, 1]);
			Assert.AreEqual(BuildingType.Headquarter, map.Buildings[0, 0].Type);
			Assert.AreSame(map.Players[0], map.Buildings[0, 0].Player);
			Assert.IsNull(map.Buildings[2, 0].Player, "neutral city");
			Assert.AreEqual(3, map.Units.Count);
			var mech = map.Units.Single(u => u.Type == "Mech");
			Assert.AreEqual(new Vector2(1, 1), mech.Position);
			Assert.AreSame(map.Players[1], mech.Player);
			Assert.AreEqual(30, mech.Life);

			// Same result as saving and loading the map.
			var loaded = MapDocument.FromMap(map, TerrainTypes);
			CollectionAssert.AreEqual(document.ToLines().ToArray(), loaded.ToLines().ToArray());
		}

		[TestMethod]
		public void TerrainCode_UsesDigitsThenLetters()
		{
			Assert.AreEqual('0', MapDocument.TerrainCode(0));
			Assert.AreEqual('9', MapDocument.TerrainCode(9));
			Assert.AreEqual('a', MapDocument.TerrainCode(10));
			Assert.AreEqual('d', MapDocument.TerrainCode(13));
		}

		[TestMethod]
		public void SetPlayerCount_AddsPlayersWithUnusedColours()
		{
			var document = TwoPlayerDocument();
			document.SetPlayerColour(1, 3); // colours 3, 2

			Assert.IsTrue(document.SetPlayerCount(4));

			CollectionAssert.AreEqual(new[] { 3, 2, 1, 4 }, document.PlayerColours.ToArray());
			Assert.IsTrue(document.HasUnsavedChanges);
			Assert.IsTrue(document.PlaceUnit(new Point(1, 1), "Infantry", 4, 10), "player 4 now exists");
		}

		[TestMethod]
		public void SetPlayerCount_RemovesTheExtraPlayersUnits_AndFreesTheirBuildings()
		{
			var document = TwoPlayerDocument();
			document.PlaceBuilding(new Point(1, 1), BuildingType.Headquarter, 2); // player 2's headquarters
			Assert.AreEqual((1, 2), document.RemovedWithPlayerCount(1));
			Assert.AreEqual((0, 0), document.RemovedWithPlayerCount(2));
			document.MarkSaved();

			Assert.IsTrue(document.SetPlayerCount(1));

			CollectionAssert.AreEqual(new[] { 1 }, document.PlayerColours.ToArray());
			Assert.IsNull(document.UnitAt(new Point(3, 1)), "player 2's tank is gone");
			Assert.IsNotNull(document.UnitAt(new Point(0, 1)), "player 1's infantry stays");
			Assert.AreEqual(new PlacedBuilding(BuildingType.Factory, 0), document.BuildingAt(new Point(3, 0)), "the factory becomes neutral");
			Assert.IsNull(document.BuildingAt(new Point(1, 1)), "headquarters can't be neutral, so it goes");
			Assert.AreEqual(new PlacedBuilding(BuildingType.Headquarter, 1), document.BuildingAt(new Point(0, 0)));
			Assert.IsTrue(document.HasUnsavedChanges);
		}

		[TestMethod]
		public void SetPlayerCount_SameOrOutOfRange()
		{
			var document = TwoPlayerDocument();

			Assert.IsFalse(document.SetPlayerCount(2));
			Assert.IsFalse(document.HasUnsavedChanges);
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.SetPlayerCount(0));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.SetPlayerCount(5));
		}

		[TestMethod]
		public void SetPlayerColour_SwapsWithThePlayerWhoHadIt()
		{
			var document = TwoPlayerDocument();

			Assert.IsTrue(document.SetPlayerColour(1, 5));
			CollectionAssert.AreEqual(new[] { 5, 2 }, document.PlayerColours.ToArray());

			Assert.IsTrue(document.SetPlayerColour(2, 5));
			CollectionAssert.AreEqual(new[] { 2, 5 }, document.PlayerColours.ToArray());

			document.MarkSaved();
			Assert.IsFalse(document.SetPlayerColour(2, 5));
			Assert.IsFalse(document.HasUnsavedChanges);

			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.SetPlayerColour(3, 1));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.SetPlayerColour(1, 0));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.SetPlayerColour(1, 6));
		}

		[TestMethod]
		public void Rename_TrimsSpaces_AndIsAnUnsavedChange()
		{
			var document = TwoPlayerDocument();

			Assert.IsTrue(document.Rename("  Island  "));

			Assert.AreEqual("Island", document.Name);
			Assert.IsTrue(document.HasUnsavedChanges);
			Assert.AreEqual("Island", document.ToLines()[2], "the title line");
		}

		[TestMethod]
		public void Rename_ToTheSameName_ChangesNothing()
		{
			var document = TwoPlayerDocument();

			Assert.IsFalse(document.Rename("Test map "));

			Assert.IsFalse(document.HasUnsavedChanges);
		}

		[TestMethod]
		public void Rename_ChangingOnlyTheCase_IsAChange()
		{
			var document = TwoPlayerDocument();

			Assert.IsTrue(document.Rename("Test Map"));

			Assert.AreEqual("Test Map", document.Name);
		}

		[TestMethod]
		public void UseFileNameAsTitle_WhenTheyDiffer_RenamesTheMap()
		{
			var document = TwoPlayerDocument();

			Assert.IsTrue(document.UseFileNameAsTitle("Island"));

			Assert.AreEqual("Island", document.Name);
			Assert.IsTrue(document.HasUnsavedChanges, "saving writes the new title");
		}

		[TestMethod]
		public void UseFileNameAsTitle_WhenTheyMatch_ChangesNothing()
		{
			var document = TwoPlayerDocument();

			Assert.IsFalse(document.UseFileNameAsTitle("Test map"));

			Assert.IsFalse(document.HasUnsavedChanges);
		}

		[TestMethod]
		public void UseFileNameAsTitle_WithAFileNameThatIsNoValidTitle_KeepsTheTitle()
		{
			var document = TwoPlayerDocument();

			Assert.IsFalse(document.UseFileNameAsTitle("#1"));

			Assert.AreEqual("Test map", document.Name);
			Assert.IsFalse(document.HasUnsavedChanges);
		}

		[TestMethod]
		[DataRow(null)]
		[DataRow("")]
		[DataRow("   ")]
		[DataRow("# comment")]
		[DataRow(" #comment")]
		[DataRow("a/b")]
		[DataRow("dot.")]
		public void Rename_ToAnInvalidName_IsRefused(string name)
		{
			var document = TwoPlayerDocument();

			Assert.ThrowsExactly<ArgumentException>(() => document.Rename(name));

			Assert.AreEqual("Test map", document.Name);
			Assert.IsFalse(document.HasUnsavedChanges);
		}

		/// <summary>A 6x6 map with a unit in the bottom-right corner and a city just above it.</summary>
		private static MapDocument SixBySix()
		{
			var document = TwoPlayerDocument();
			document.Resize(6, 6);
			document.PlaceUnit(new Point(5, 5), "Infantry", 1, 10);
			document.PlaceBuilding(new Point(5, 4), BuildingType.City, 0);
			document.PaintTerrain(new Point(1, 4), 4);
			document.MarkSaved();
			return document;
		}

		[TestMethod]
		public void Resize_Grows_WithPlainsAtTheBottomAndRight()
		{
			var document = TwoPlayerDocument();

			Assert.IsTrue(document.Resize(6, 5));

			Assert.AreEqual(6, document.Width);
			Assert.AreEqual(5, document.Height);
			Assert.AreEqual(11, document.TerrainAt(new Point(1, 2)), "existing terrain stays");
			Assert.AreEqual(0, document.TerrainAt(new Point(5, 4)));
			Assert.AreEqual(0, document.TerrainAt(new Point(5, 0)));
			Assert.AreEqual(3, document.Buildings.Count);
			Assert.AreEqual(2, document.Units.Count);
			Assert.IsTrue(document.HasUnsavedChanges);
			Assert.AreEqual(6, Reload(document).Width, "still a valid map");
		}

		[TestMethod]
		public void Resize_Shrinks_RemovingWhatIsOutside()
		{
			var document = SixBySix();
			Assert.AreEqual((1, 0), document.RemovedByResize(6, 5), "only the unit is on the last row");
			Assert.AreEqual((1, 1), document.RemovedByResize(5, 6), "both are in the last column");
			Assert.AreEqual((0, 0), document.RemovedByResize(6, 6));

			Assert.IsTrue(document.Resize(5, 5));

			Assert.AreEqual(5, document.Width);
			Assert.AreEqual(5, document.Height);
			Assert.IsNull(document.UnitAt(new Point(5, 5)));
			Assert.IsNull(document.BuildingAt(new Point(5, 4)));
			Assert.AreEqual(3, document.Buildings.Count, "the three original buildings stay");
			Assert.AreEqual(2, document.Units.Count, "the two original units stay");
			Assert.AreEqual(4, document.TerrainAt(new Point(1, 4)), "tiles that stay keep their terrain");
		}

		[TestMethod]
		public void Resize_SameOrOutOfRange()
		{
			var document = SixBySix();

			Assert.IsFalse(document.Resize(6, 6));
			Assert.IsFalse(document.HasUnsavedChanges);
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.Resize(4, 5));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.Resize(5, 4));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.Resize(31, 5));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.Resize(5, 21));
			Assert.IsTrue(document.Resize(30, 20), "the largest size");
		}

		[TestMethod]
		public void Contains()
		{
			var document = TwoPlayerDocument();

			Assert.IsTrue(document.Contains(new Point(0, 0)));
			Assert.IsTrue(document.Contains(new Point(3, 2)));
			Assert.IsFalse(document.Contains(new Point(4, 0)));
			Assert.IsFalse(document.Contains(new Point(0, 3)));
			Assert.IsFalse(document.Contains(new Point(-1, 0)));
			Assert.IsFalse(document.Contains(new Point(0, -1)));
		}

		[TestMethod]
		public void PaintTerrain()
		{
			var document = TwoPlayerDocument();

			Assert.IsFalse(document.PaintTerrain(new Point(0, 0), 0), "already plains");
			Assert.IsFalse(document.HasUnsavedChanges);

			Assert.IsTrue(document.PaintTerrain(new Point(0, 0), 3));
			Assert.AreEqual(3, document.TerrainAt(new Point(0, 0)));
			Assert.IsTrue(document.HasUnsavedChanges);

			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PaintTerrain(new Point(0, 0), TerrainTypes.Length));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PaintTerrain(new Point(0, 0), -1));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PaintTerrain(new Point(9, 9), 0));
		}

		[TestMethod]
		public void PlaceBuilding_AddsOrReplaces()
		{
			var document = TwoPlayerDocument();

			Assert.IsTrue(document.PlaceBuilding(new Point(1, 1), BuildingType.Airport, 2));
			Assert.AreEqual(new PlacedBuilding(BuildingType.Airport, 2), document.BuildingAt(new Point(1, 1)));

			Assert.IsTrue(document.PlaceBuilding(new Point(1, 1), BuildingType.Airport, 0), "change of owner");
			Assert.AreEqual(new PlacedBuilding(BuildingType.Airport, 0), document.BuildingAt(new Point(1, 1)));

			document.MarkSaved();
			Assert.IsFalse(document.PlaceBuilding(new Point(1, 1), BuildingType.Airport, 0), "same building");
			Assert.IsFalse(document.HasUnsavedChanges);
		}

		[TestMethod]
		public void PlaceBuilding_RejectsBadValues()
		{
			var document = TwoPlayerDocument();

			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PlaceBuilding(new Point(1, 1), (BuildingType)5, 1));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PlaceBuilding(new Point(1, 1), (BuildingType)(-1), 1));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PlaceBuilding(new Point(1, 1), BuildingType.Headquarter, 3), "only two players");
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PlaceBuilding(new Point(1, 1), BuildingType.Headquarter, -1));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PlaceBuilding(new Point(4, 1), BuildingType.Headquarter, 1));
		}

		[TestMethod]
		public void PlaceUnit_AddsOrReplaces()
		{
			var document = TwoPlayerDocument();

			Assert.IsTrue(document.PlaceUnit(new Point(0, 1), "Mech", 2, 5));
			Assert.AreEqual(new PlacedUnit("Mech", 2, 5), document.UnitAt(new Point(0, 1)));
			Assert.AreEqual(2, document.Units.Count);

			document.MarkSaved();
			Assert.IsFalse(document.PlaceUnit(new Point(0, 1), "Mech", 2, 5));
			Assert.IsFalse(document.HasUnsavedChanges);

			Assert.IsTrue(document.PlaceUnit(new Point(0, 0), "Infantry", 1, 10), "units can stand on buildings");
			Assert.IsNotNull(document.BuildingAt(new Point(0, 0)));
		}

		[TestMethod]
		public void PlaceUnit_RejectsBadValues()
		{
			var document = TwoPlayerDocument();

			Assert.ThrowsExactly<ArgumentException>(() => document.PlaceUnit(new Point(1, 1), "Dragon", 1, 10));
			Assert.ThrowsExactly<ArgumentException>(() => document.PlaceUnit(new Point(1, 1), null, 1, 10));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PlaceUnit(new Point(1, 1), "Infantry", 0, 10), "units need an owner");
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PlaceUnit(new Point(1, 1), "Infantry", 3, 10));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PlaceUnit(new Point(1, 1), "Infantry", 1, 0));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PlaceUnit(new Point(1, 1), "Infantry", 1, 11));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.PlaceUnit(new Point(-1, 1), "Infantry", 1, 10));
		}

		[TestMethod]
		public void Erase_RemovesTheUnitFirst_ThenTheBuilding()
		{
			var document = TwoPlayerDocument();
			document.PlaceUnit(new Point(0, 0), "Infantry", 1, 10);

			Assert.IsTrue(document.Erase(new Point(0, 0)));
			Assert.IsNull(document.UnitAt(new Point(0, 0)));
			Assert.IsNotNull(document.BuildingAt(new Point(0, 0)));

			Assert.IsTrue(document.Erase(new Point(0, 0)));
			Assert.IsNull(document.BuildingAt(new Point(0, 0)));

			document.MarkSaved();
			Assert.IsFalse(document.Erase(new Point(0, 0)), "nothing left; terrain stays");
			Assert.IsFalse(document.HasUnsavedChanges);
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.Erase(new Point(0, 5)));
		}
	}
}
