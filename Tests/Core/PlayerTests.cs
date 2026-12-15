using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	[TestClass]
	public class PlayerTests
	{
		[TestMethod]
		public void Constructor_SetsTheInitialState()
		{
			var player = new Player(3, 2, 500);

			Assert.AreEqual(3, player.Number);
			Assert.AreEqual(2, player.Version);
			Assert.AreEqual(500, player.Money);
			Assert.IsFalse(player.IsAI);
			Assert.IsFalse(player.Defeated);
			Assert.IsNull(player.DefeatReason);
			Assert.AreEqual(0, player.Buildings.Count);
			Assert.AreEqual(0, player.Units.Count);
		}

		[TestMethod]
		public void PlayerAI_IsAI()
		{
			Assert.IsTrue(new PlayerAI(2, 2).IsAI);
		}

		[TestMethod]
		public void Income_Is1000PerBuildingUpTo99000()
		{
			var player = new Player(1, 1);
			Assert.AreEqual(0, player.Income);

			for (var i = 0; i < 3; ++i)
				new Building(BuildingType.City, player, new Vector2(i, 0));
			Assert.AreEqual(3000, player.Income);

			for (var i = 3; i < 120; ++i)
				new Building(BuildingType.City, player, new Vector2(i, 0));
			Assert.AreEqual(99000, player.Income);
		}

		[TestMethod]
		public void NextTurn_AddsIncomeAndReadiesTheUnits()
		{
			var player = new Player(1, 1, 100);
			new Building(BuildingType.City, player, Vector2.Zero);
			var unit = TestData.Catalog().Create("Infantry", player, Vector2.Zero);
			unit.Moved = true;

			player.NextTurn();

			Assert.AreEqual(1100, player.Money);
			Assert.IsFalse(unit.Moved);
		}

		[TestMethod]
		public void Defeat_KeepsTheFirstReason()
		{
			var player = new Player(1, 1);

			player.Defeat("first");
			player.Defeat("second");

			Assert.IsTrue(player.Defeated);
			Assert.AreEqual("first", player.DefeatReason);
		}

		[TestMethod]
		public void GetEliminationReason_WithUnits_IsNull()
		{
			var player = new Player(1, 1);
			TestData.Catalog().Create("Infantry", player, Vector2.Zero);

			Assert.IsNull(player.GetEliminationReason(TestData.Catalog()));
		}

		[TestMethod]
		public void GetEliminationReason_WithoutUnitsOrBuildings_NoFactory()
		{
			var player = new Player(1, 1);

			Assert.AreEqual("Player 1 has no units and no factory to build more.", player.GetEliminationReason(TestData.Catalog()));
		}

		[TestMethod]
		public void GetEliminationReason_WithOnlyCities_NoFactory()
		{
			var player = new Player(2, 1, 50000);
			new Building(BuildingType.City, player, Vector2.Zero);
			new Building(BuildingType.Headquarter, player, Vector2.One);

			Assert.AreEqual("Player 2 has no units and no factory to build more.", player.GetEliminationReason(TestData.Catalog()));
		}

		[TestMethod]
		[DataRow(BuildingType.Factory)]
		[DataRow(BuildingType.Port)]
		[DataRow(BuildingType.Airport)]
		public void GetEliminationReason_WithAProductionBuilding_IsNull(BuildingType building)
		{
			var broke = new Player(1, 1, 0);
			new Building(building, broke, Vector2.Zero);
			var rich = new Player(2, 1, 50000);
			new Building(building, rich, Vector2.Zero);

			Assert.IsNull(broke.GetEliminationReason(TestData.Catalog()), "no money, but the building earns income");
			Assert.IsNull(rich.GetEliminationReason(TestData.Catalog()), "can afford a unit");
		}

		[TestMethod]
		public void GetEliminationReason_UsesTheGivenCatalogue()
		{
			var units = TestData.UnitsXml();
			foreach (var unit in units.Root.Elements().Where(u => (string)u.Attribute("Building") == "Factory"))
				unit.SetAttributeValue("Building", "Port");
			var nothingFromFactories = UnitCatalog.FromXml(units, TestData.DamageChartXml());
			var player = new Player(1, 1, 50000);
			new Building(BuildingType.Factory, player, Vector2.Zero);

			Assert.IsNull(player.GetEliminationReason(TestData.Catalog()));
			Assert.AreEqual("Player 1 has no units and no factory to build more.", player.GetEliminationReason(nothingFromFactories));
		}
	}
}
