using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Maps that limit which units can be bought (#128).</summary>
	[TestClass]
	public class AllowedUnitsTests
	{
		private static readonly Terrain[] TerrainTypes = GameData.CreateTerrains();

		[TestInitialize]
		public void SetUp() => TestData.UseEnglish();

		private static Map Parse(IEnumerable<string> lines) =>
			Map.Parse("test", lines, TerrainTypes, TestData.Catalog(), (index, version) => new Player(index + 1, version));

		private static Map MapAllowing(string line) => Parse(MapTests.TwoPlayerMap().Append(line));

		// ---- The catalogue ----

		[TestMethod]
		public void ACatalogue_AllowsEverything_UntilItIsLimited()
		{
			var all = TestData.Catalog();

			var limited = all.AllowingOnly(new[] { "Tank", "Infantry" });

			Assert.IsTrue(all.AllowsEverything);
			CollectionAssert.AreEqual(all.Types.ToArray(), all.AllowedTypes.ToArray());
			Assert.IsFalse(limited.AllowsEverything);
			CollectionAssert.AreEqual(new[] { "Infantry", "Tank" }, limited.AllowedTypes.ToArray(), "in the catalogue's order");
			Assert.IsTrue(limited.IsAllowed("Tank"));
			Assert.IsFalse(limited.IsAllowed("Mech"));
		}

		[TestMethod]
		public void AllowingOnly_LeavesTheOtherUnitsInTheGame()
		{
			var limited = TestData.Catalog().AllowingOnly(new[] { "Infantry" });

			Assert.AreEqual(TestData.UnitTypes().Count, limited.Types.Count());
			var tank = limited.Create("Tank", new Player(1, 1), Point.Zero);
			Assert.AreEqual("Tank", tank.Type, "one placed on the map still works");
			Assert.IsTrue(limited.BaseDamage("Tank", "Infantry") > 0);
		}

		[TestMethod]
		public void AllowingOnly_RefusesUnknownTypes()
		{
			Assert.ThrowsExactly<ArgumentException>(() => TestData.Catalog().AllowingOnly(new[] { "Infantry", "Dragon" }));
		}

		// ---- Buying ----

		[TestMethod]
		public void TheBuildMenu_OffersOnlyAllowedUnits()
		{
			var red = new Player(1, 1);
			var board = new Board(5, 5, red, new Player(2, 2)) { Catalog = TestData.Catalog().AllowingOnly(new[] { "Infantry", "Tank", "Fighter" }) };
			board.AddBuilding(BuildingType.Factory, red, 2, 2);
			board.AddBuilding(BuildingType.Port, red, 3, 3);
			var session = board.Session();

			CollectionAssert.AreEqual(new[] { "Infantry", "Tank", GameSession.ActionCancel }, session.MenuForTile(new Point(2, 2)).Actions.ToArray());
			CollectionAssert.AreEqual(new[] { GameSession.ActionEndTurn }, session.MenuForTile(new Point(3, 3)).Actions.ToArray(), "no ship is allowed");
		}

		[TestMethod]
		public void TheComputer_BuysOnlyAllowedUnits()
		{
			var ai = new PlayerAI(2, 2) { Money = 100000 };
			var board = new Board(9, 9, new Player(1, 1), ai) { Catalog = TestData.Catalog().AllowingOnly(new[] { "Artillery" }) };
			board.AddBuilding(BuildingType.Factory, ai, 1, 1);
			board.AddBuilding(BuildingType.Airport, ai, 2, 2);

			var bought = AIPurchasing.BuyUnits(ai, board.Buildings, board.Units, DecisionFactory.CreateDefault(), board.Catalog);

			Assert.AreEqual("Artillery", bought.Single().Type);
		}

		[TestMethod]
		public void APlayer_WhoseBuildingsMakeNothingAllowed_IsOutWithoutUnits()
		{
			var red = new Player(1, 1) { Money = 100000 };
			var board = new Board(5, 5, red, new Player(2, 2));
			board.AddBuilding(BuildingType.Factory, red, 2, 2);

			Assert.IsNull(red.GetEliminationReason(board.Catalog));
			Assert.IsNotNull(red.GetEliminationReason(board.Catalog.AllowingOnly(new[] { "Lander" })));
		}

		// ---- Map files ----

		[TestMethod]
		public void AMapFile_WithoutAnAllowedLine_AllowsEverything()
		{
			Assert.IsTrue(Parse(MapTests.TwoPlayerMap()).Catalog.AllowsEverything);
		}

		[TestMethod]
		public void AMapFile_ListsTheAllowedUnits()
		{
			var map = MapAllowing("allowed: Medium Tank; Infantry ;");

			CollectionAssert.AreEqual(new[] { "Infantry", "Medium Tank" }, map.Catalog.AllowedTypes.ToArray());
			Assert.AreEqual(2, map.Units.Count, "the Tank on the map stays");
		}

		[TestMethod]
		public void AMapFile_WithAnEmptyList_AllowsNothing()
		{
			Assert.AreEqual(0, MapAllowing("allowed:").Catalog.AllowedTypes.Count());
		}

		[TestMethod]
		public void AMapFile_AllowingAnUnknownUnit_IsInvalid()
		{
			var e = Assert.ThrowsExactly<InvalidDataException>(() => MapAllowing("allowed:Infantry;Dragon"));
			StringAssert.Contains(e.Message, "Unknown unit type \"Dragon\".");
		}

		// ---- The map editor ----

		[TestMethod]
		public void ADocument_AllowsEverything_AndDoesntListIt()
		{
			var document = MapDocumentTests.TwoPlayerDocument();

			CollectionAssert.AreEqual(TestData.UnitTypes().ToArray(), document.UnitTypes.ToArray());
			Assert.IsTrue(document.UnitTypes.All(document.IsAllowed));
			Assert.IsFalse(document.ToLines().Any(l => l.StartsWith("allowed")));
		}

		[TestMethod]
		public void SetAllowed_IsKeptInTheFile()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			foreach (var type in document.UnitTypes.Where(t => t != "Infantry" && t != "Medium Tank").ToList())
				Assert.IsTrue(document.SetAllowed(type, false));
			Assert.IsTrue(document.HasUnsavedChanges);

			Assert.AreEqual("allowed:Infantry;Medium Tank", document.ToLines().Last());
			var copy = MapDocument.FromMap(Parse(document.ToLines()), TerrainTypes);

			CollectionAssert.AreEqual(new[] { "Infantry", "Medium Tank" }, copy.UnitTypes.Where(copy.IsAllowed).ToArray());
			CollectionAssert.AreEqual(document.ToLines().ToArray(), copy.ToLines().ToArray());
		}

		[TestMethod]
		public void SetAllowed_ChangesNothing_WhenItIsAlreadySo()
		{
			var document = MapDocumentTests.TwoPlayerDocument();

			Assert.IsFalse(document.SetAllowed("Tank", true));
			Assert.IsFalse(document.HasUnsavedChanges);
		}

		[TestMethod]
		public void AllowingTheLastUnitAgain_AllowsEverything()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.SetAllowed("Tank", false);

			document.SetAllowed("Tank", true);

			Assert.IsTrue(document.Catalog.AllowsEverything);
			Assert.IsFalse(document.ToLines().Any(l => l.StartsWith("allowed")));
		}

		[TestMethod]
		public void AllowsAnyUnit_IsFalseOnceNoneIsLeft()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			Assert.IsTrue(document.AllowsAnyUnit);

			foreach (var type in document.UnitTypes.ToList())
				document.SetAllowed(type, false);

			Assert.IsFalse(document.AllowsAnyUnit);
		}

		[TestMethod]
		public void SetAllowed_RefusesUnknownTypes()
		{
			Assert.ThrowsExactly<ArgumentException>(() => MapDocumentTests.TwoPlayerDocument().SetAllowed("Dragon", false));
		}

		[TestMethod]
		public void ToMap_KeepsTheAllowedUnits()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.SetAllowed("Tank", false);

			var map = document.ToMap(TerrainTypes, (index, colour) => new Player(index + 1, colour));

			Assert.IsFalse(map.Catalog.IsAllowed("Tank"));
			Assert.AreEqual(2, map.Units.Count, "the Tank on the map stays");
		}
	}
}
