using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Editor;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class EditorItemsTests
	{
		private static readonly Terrain[] Terrains = GameData.CreateTerrains();

		private static EditorItems Items() => new EditorItems(Terrains, TestData.Catalog().Types);

		[TestMethod]
		public void Count_IsEachToolsChoices_AndNoneForTheEraser()
		{
			var items = Items();

			Assert.AreEqual(Terrains.Length, items.Count(EditorTool.Terrain));
			Assert.AreEqual(GameData.BuildingTypes.Length, items.Count(EditorTool.Building));
			Assert.AreEqual(TestData.Catalog().Types.Count(), items.Count(EditorTool.Unit));
			Assert.AreEqual(0, items.Count(EditorTool.Erase));
		}

		[TestMethod]
		public void MostItems_IsTheLargestCount()
		{
			var items = Items();

			var counts = Enum.GetValues<EditorTool>().Select(items.Count).ToArray();
			Assert.AreEqual(counts.Max(), items.MostItems);
		}

		[TestMethod]
		public void UnitTypes_AreSortedOrdinally()
		{
			var items = new EditorItems(Terrains, new[] { "tank", "Tank", "Artillery", "B-Copter" });

			CollectionAssert.AreEqual(new[] { "Artillery", "B-Copter", "Tank", "tank" }, items.UnitTypes.ToArray());
		}

		[TestMethod]
		public void Select_ThenSelectedIndex_RoundTrips_ForEveryItem()
		{
			var items = Items();
			var tools = new EditorTools(TestData.Catalog());

			foreach (var tool in new[] { EditorTool.Terrain, EditorTool.Building, EditorTool.Unit })
			{
				tools.Tool = tool;
				for (var i = 0; i < items.Count(tool); ++i)
				{
					items.Select(tools, i);
					Assert.AreEqual(i, items.SelectedIndex(tools), $"{tool} item {i}");
				}
			}
		}

		[TestMethod]
		public void Select_SetsTheToolsChoice()
		{
			var items = Items();
			var tools = new EditorTools(TestData.Catalog());

			items.Select(tools, 2);
			Assert.AreEqual(2, tools.Terrain);

			tools.Tool = EditorTool.Building;
			items.Select(tools, 1);
			Assert.AreEqual(GameData.BuildingTypes[1], tools.Building);

			tools.Tool = EditorTool.Unit;
			items.Select(tools, 0);
			Assert.AreEqual(items.UnitTypes[0], tools.Unit);
			Assert.AreEqual(2, tools.Terrain, "other tools keep their choice");
		}

		[TestMethod]
		public void SelectedIndex_FindsTheUnitInSortedOrder()
		{
			var items = Items();
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Unit, Unit = "Tank" };

			Assert.AreEqual("Tank", items.UnitTypes[items.SelectedIndex(tools)]);
		}

		[TestMethod]
		public void Eraser_HasNothingSelected_AndSelectChangesNothing()
		{
			var items = Items();
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Erase, Terrain = 3 };

			Assert.AreEqual(-1, items.SelectedIndex(tools));
			items.Select(tools, 0);
			Assert.AreEqual(3, tools.Terrain);
			Assert.AreEqual("Infantry", tools.Unit);
		}

		[TestMethod]
		public void Name_IsTheItemsDisplayName()
		{
			var items = Items();

			Assert.AreEqual(DisplayNames.Terrain(Terrains[1].Type), items.Name(EditorTool.Terrain, 1));
			Assert.AreEqual(DisplayNames.Building(GameData.BuildingTypes[2]), items.Name(EditorTool.Building, 2));
			Assert.AreEqual(DisplayNames.Unit(items.UnitTypes[3]), items.Name(EditorTool.Unit, 3));
			Assert.AreEqual(string.Empty, items.Name(EditorTool.Erase, 0));
		}
	}
}
