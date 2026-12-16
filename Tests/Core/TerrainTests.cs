using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Tests.Core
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
			Assert.AreEqual(1, terrain.MoveCosts[MoveType.Infantry]);
			Assert.AreEqual(2, terrain.MoveCosts[MoveType.Bazooka]);
			Assert.AreEqual(3, terrain.MoveCosts[MoveType.TireA]);
			Assert.AreEqual(4, terrain.MoveCosts[MoveType.TireB]);
			Assert.AreEqual(5, terrain.MoveCosts[MoveType.Tank]);
			Assert.AreEqual(6, terrain.MoveCosts[MoveType.Air]);
			Assert.AreEqual(7, terrain.MoveCosts[MoveType.Ship]);
			Assert.AreEqual(8, terrain.MoveCosts[MoveType.Transport]);
		}

		[TestMethod]
		public void Sea_IsOnlyForShipsAndAircraft()
		{
			var sea = GameData.CreateTerrains().Single(t => t.Type == "Sea");

			Assert.AreEqual(-1, sea.MoveCosts[MoveType.Infantry]);
			Assert.AreEqual(-1, sea.MoveCosts[MoveType.Tank]);
			Assert.AreEqual(1, sea.MoveCosts[MoveType.Air]);
			Assert.AreEqual(1, sea.MoveCosts[MoveType.Ship]);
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
		public void BuildingTypes_FollowTheMapFileOrder()
		{
			CollectionAssert.AreEqual(
				new[] { BuildingType.Headquarter, BuildingType.City, BuildingType.Factory, BuildingType.Port, BuildingType.Airport },
				GameData.BuildingTypes);
			CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, GameData.BuildingTypes.Select(b => (int)b).ToArray(), "the numbers in map files");
		}
	}
}
