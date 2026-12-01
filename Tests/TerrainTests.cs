using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TBS.Tests
{
	[TestClass]
	public class TerrainTests
	{
		[TestMethod]
		public void CreateTerrains_FollowsTheMapFileOrder()
		{
			var terrains = GameData.CreateTerrains();

			CollectionAssert.AreEqual(
				new[] { "Plains", "Road", "Wood", "Mountain", "Wasteland", "Ruins", "Sea", "BridgeSea", "BridgeRiver", "River", "Beach", "Rough Sea", "Mist", "Reef" },
				terrains.Select(t => t.Type).ToArray());
		}

		[TestMethod]
		public void CreateTerrains_ReturnsNewInstancesEachTime()
		{
			Assert.AreNotSame(GameData.CreateTerrains()[0], GameData.CreateTerrains()[0]);
		}

		[TestMethod]
		public void Constructor_MapsMoveCostsInOrder()
		{
			var terrain = new Terrain("Test", true, 3, 1, 2, 3, 4, 5, 6, 7, 8);

			Assert.AreEqual("Test", terrain.Type);
			Assert.IsTrue(terrain.Hiding);
			Assert.AreEqual(3, terrain.Defense);
			Assert.AreEqual(1, terrain.MoveCosts[Unit.MoveType.Infantry]);
			Assert.AreEqual(2, terrain.MoveCosts[Unit.MoveType.Bazooka]);
			Assert.AreEqual(3, terrain.MoveCosts[Unit.MoveType.TireA]);
			Assert.AreEqual(4, terrain.MoveCosts[Unit.MoveType.TireB]);
			Assert.AreEqual(5, terrain.MoveCosts[Unit.MoveType.Tank]);
			Assert.AreEqual(6, terrain.MoveCosts[Unit.MoveType.Air]);
			Assert.AreEqual(7, terrain.MoveCosts[Unit.MoveType.Ship]);
			Assert.AreEqual(8, terrain.MoveCosts[Unit.MoveType.Transport]);
		}

		[TestMethod]
		public void Sea_IsOnlyForShipsAndAircraft()
		{
			var sea = GameData.CreateTerrains().Single(t => t.Type == "Sea");

			Assert.AreEqual(-1, sea.MoveCosts[Unit.MoveType.Infantry]);
			Assert.AreEqual(-1, sea.MoveCosts[Unit.MoveType.Tank]);
			Assert.AreEqual(1, sea.MoveCosts[Unit.MoveType.Air]);
			Assert.AreEqual(1, sea.MoveCosts[Unit.MoveType.Ship]);
		}

		[TestMethod]
		[DataRow("Sea", true, false, false)]
		[DataRow("BridgeSea", true, false, true)]
		[DataRow("Beach", true, false, false)]
		[DataRow("Rough Sea", true, false, false)]
		[DataRow("Reef", true, false, false)]
		[DataRow("Mist", true, false, false)]
		[DataRow("River", false, true, false)]
		[DataRow("BridgeRiver", false, true, true)]
		[DataRow("Road", false, false, true)]
		[DataRow("Plains", false, false, false)]
		[DataRow("Mountain", false, false, false)]
		public void TileGroups(string type, bool sea, bool river, bool road)
		{
			var terrain = GameData.CreateTerrains().Single(t => t.Type == type);

			Assert.AreEqual(sea, terrain.IsSea(), "IsSea");
			Assert.AreEqual(river, terrain.IsRiver(), "IsRiver");
			Assert.AreEqual(road, terrain.IsRoad(), "IsRoad");
		}

		[TestMethod]
		public void UnitSpriteNames_CoverEveryUnitInUnitsXml()
		{
			CollectionAssert.AreEquivalent(TestData.UnitTypes().ToList(), GameData.UnitSpriteNames.Keys.ToList());
		}

		[TestMethod]
		public void BuildingTypes_FollowTheMapFileOrder()
		{
			CollectionAssert.AreEqual(new[] { "Headquarter", "City", "Factory", "Port", "Airport" }, GameData.BuildingTypes);
		}
	}
}
