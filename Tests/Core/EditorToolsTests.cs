using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Editor;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	[TestClass]
	public class EditorToolsTests
	{
		/// <summary>An empty plain tile of the two-player test map, for carriers.</summary>
		private static readonly Point Carrier = new Point(1, 1);

		[TestMethod]
		public void Defaults()
		{
			var tools = new EditorTools(TestData.Catalog());

			Assert.AreEqual(EditorTool.Terrain, tools.Tool);
			Assert.AreEqual(0, tools.Terrain);
			Assert.AreEqual(BuildingType.Headquarter, tools.Building);
			Assert.AreEqual("Infantry", tools.Unit);
			Assert.AreEqual(1, tools.Owner);
			Assert.AreEqual(10, tools.Life);
			Assert.IsFalse(tools.IsStroking);
		}

		[TestMethod]
		public void Terrain_PaintsTheSelectedTerrain()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools(TestData.Catalog()) { Terrain = 3 };

			Assert.IsTrue(tools.Apply(document, new Point(1, 1)));
			Assert.AreEqual(3, document.TerrainAt(new Point(1, 1)));
		}

		[TestMethod]
		public void Building_PlacesTheSelectedBuildingForTheOwner()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Building, Building = BuildingType.Airport, Owner = 0 };

			Assert.IsTrue(tools.Apply(document, new Point(1, 1)));
			Assert.AreEqual(new PlacedBuilding(BuildingType.Airport, 0), document.BuildingAt(new Point(1, 1)));
		}

		[TestMethod]
		public void Unit_PlacesTheSelectedUnit_AndIsNeverNeutral()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Unit, Unit = "Mech", Owner = 0, Life = 4 };

			Assert.IsTrue(tools.Apply(document, new Point(1, 1)));
			Assert.AreEqual(new PlacedUnit("Mech", 1, 4), document.UnitAt(new Point(1, 1)));
		}

		[TestMethod]
		public void AnOwnerBeyondThePlayers_GoesToTheLastPlayer()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Unit, Owner = 4 };

			tools.Apply(document, new Point(1, 1));

			Assert.AreEqual(2, document.UnitAt(new Point(1, 1)).Value.Owner);
		}

		[TestMethod]
		public void Erase_RemovesWhatIsOnTop()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Erase };

			Assert.IsTrue(tools.Apply(document, new Point(0, 1)));
			Assert.IsNull(document.UnitAt(new Point(0, 1)));
		}

		[TestMethod]
		public void Unit_OnTheOwnersCarrier_PutsTheUnitAboard_OnePerClick()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.PlaceUnit(Carrier, "Rig", 1, 10);
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Unit, Unit = "Mech", Owner = 1, Life = 6 };

			Assert.IsTrue(tools.Apply(document, Carrier));
			Assert.IsTrue(tools.Apply(document, Carrier));

			Assert.AreEqual(new PlacedUnit("Rig", 1, 10), document.UnitAt(Carrier));
			CollectionAssert.AreEqual(
				new[] { new PlacedUnit("Mech", 1, 6), new PlacedUnit("Mech", 1, 6) },
				document.CargoAt(Carrier).ToArray());
		}

		[TestMethod]
		public void Unit_OnAFullCarrier_ChangesNothing()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.PlaceUnit(Carrier, "Rig", 1, 10);
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Unit, Unit = "Infantry", Owner = 1 };
			for (var i = 0; i < 4; ++i)
				Assert.IsTrue(tools.Apply(document, Carrier), "a Rig has room for 4 Infantry");
			document.MarkSaved();

			Assert.IsFalse(tools.Apply(document, Carrier));
			Assert.AreEqual(4, document.CargoAt(Carrier).Count);
			Assert.AreEqual("Rig", document.UnitAt(Carrier).Value.Type);
			Assert.IsFalse(document.HasUnsavedChanges);
		}

		[TestMethod]
		public void Unit_OfATypeTheCarrierDoesntTake_ReplacesIt()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.PlaceUnit(Carrier, "Rig", 1, 10);
			document.LoadUnit(Carrier, "Infantry", 10);
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Unit, Unit = "Tank", Owner = 1 };

			Assert.IsTrue(tools.Apply(document, Carrier));

			Assert.AreEqual(new PlacedUnit("Tank", 1, 10), document.UnitAt(Carrier));
			Assert.AreEqual(0, document.CargoAt(Carrier).Count);
		}

		[TestMethod]
		public void Unit_OfTheCarriersOwnType_ChangesItsLife_AndKeepsTheUnitsAboard()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.PlaceUnit(Carrier, "Rig", 1, 10);
			document.LoadUnit(Carrier, "Infantry", 10);
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Unit, Unit = "Rig", Owner = 1, Life = 5 };

			Assert.IsTrue(tools.Apply(document, Carrier));

			Assert.AreEqual(new PlacedUnit("Rig", 1, 5), document.UnitAt(Carrier));
			Assert.AreEqual(1, document.CargoAt(Carrier).Count);
		}

		[TestMethod]
		public void Unit_OnAnotherPlayersCarrier_ReplacesIt()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.PlaceUnit(Carrier, "Rig", 2, 10);
			document.LoadUnit(Carrier, "Infantry", 10);
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Unit, Unit = "Infantry", Owner = 1 };

			Assert.IsTrue(tools.Apply(document, Carrier));

			Assert.AreEqual(new PlacedUnit("Infantry", 1, 10), document.UnitAt(Carrier));
			Assert.AreEqual(0, document.CargoAt(Carrier).Count);
		}

		[TestMethod]
		public void Erase_EmptiesALoadedCarrierOneUnitPerClick_ThenRemovesIt()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.PlaceUnit(Carrier, "Rig", 1, 10);
			document.LoadUnit(Carrier, "Infantry", 10);
			document.LoadUnit(Carrier, "Mech", 10);
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Erase };

			Assert.IsTrue(tools.Stroke(document, Carrier));
			Assert.IsFalse(tools.Stroke(document, Carrier), "holding still");
			CollectionAssert.AreEqual(new[] { new PlacedUnit("Infantry", 1, 10) }, document.CargoAt(Carrier).ToArray());
			tools.EndStroke();

			Assert.IsTrue(tools.Stroke(document, Carrier));
			tools.EndStroke();
			Assert.AreEqual(0, document.CargoAt(Carrier).Count);
			Assert.IsNotNull(document.UnitAt(Carrier), "the carrier stays until it is empty");

			Assert.IsTrue(tools.Stroke(document, Carrier));
			Assert.IsNull(document.UnitAt(Carrier));
		}

		[TestMethod]
		public void Life_IsKeptBetween1And10()
		{
			var tools = new EditorTools(TestData.Catalog()) { Life = 0 };
			Assert.AreEqual(1, tools.Life);
			tools.Life = 11;
			Assert.AreEqual(10, tools.Life);
			tools.Life = 5;
			Assert.AreEqual(5, tools.Life);
		}

		[TestMethod]
		public void Unit_MustBeKnown()
		{
			var tools = new EditorTools(TestData.Catalog());

			Assert.ThrowsExactly<ArgumentException>(() => tools.Unit = "Dragon");
			Assert.ThrowsExactly<ArgumentException>(() => tools.Unit = null);
			tools.Unit = "Tank";
			Assert.AreEqual("Tank", tools.Unit);
		}

		[TestMethod]
		public void Stroke_ChangesEachTileOnce_UntilReleased()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.PlaceUnit(new Point(0, 0), "Infantry", 1, 10); // on player 1's headquarters
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Erase };

			Assert.IsTrue(tools.Stroke(document, new Point(0, 0)));
			Assert.IsTrue(tools.IsStroking);
			Assert.IsFalse(tools.Stroke(document, new Point(0, 0)), "holding still");
			Assert.IsNotNull(document.BuildingAt(new Point(0, 0)), "only the unit went");

			Assert.IsTrue(tools.Stroke(document, new Point(0, 1)), "dragging to the next tile");
			Assert.IsFalse(tools.Stroke(document, new Point(0, 0)), "dragging back");

			tools.EndStroke();
			Assert.IsFalse(tools.IsStroking);
			Assert.IsTrue(tools.Stroke(document, new Point(0, 0)), "a new click");
			Assert.IsNull(document.BuildingAt(new Point(0, 0)));
		}

		[TestMethod]
		public void Stroke_IgnoresTilesOutsideTheMap()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools(TestData.Catalog());

			Assert.IsFalse(tools.Stroke(document, new Point(-1, 0)));
			Assert.IsFalse(tools.Stroke(document, new Point(4, 0)));
			Assert.IsFalse(tools.IsStroking);
		}

		[TestMethod]
		public void NextOwner_CyclesThroughNeutralAndPlayers_ForBuildings()
		{
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Building, Owner = 0 };

			tools.NextOwner(2);
			Assert.AreEqual(1, tools.Owner);
			tools.NextOwner(2);
			Assert.AreEqual(2, tools.Owner);
			tools.NextOwner(2);
			Assert.AreEqual(0, tools.Owner);
		}

		[TestMethod]
		public void NextOwner_SkipsNeutral_ForUnits()
		{
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Unit, Owner = 0 };

			tools.NextOwner(3);
			Assert.AreEqual(1, tools.Owner);
			tools.NextOwner(3);
			tools.NextOwner(3);
			Assert.AreEqual(3, tools.Owner);
			tools.NextOwner(3);
			Assert.AreEqual(1, tools.Owner);

			tools.Owner = 4;
			tools.NextOwner(2);
			Assert.AreEqual(1, tools.Owner, "an owner beyond the players wraps");
		}

		[TestMethod]
		public void OwnerFor_AllowsNeutral_ForBuildingsOnly()
		{
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Building, Owner = 0 };
			Assert.AreEqual(0, tools.OwnerFor(2));

			tools.Tool = EditorTool.Unit;
			Assert.AreEqual(1, tools.OwnerFor(2), "units go to player 1");
		}

		[TestMethod]
		public void OwnerFor_IsAtMostTheLastPlayer()
		{
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Building, Owner = 4 };
			Assert.AreEqual(2, tools.OwnerFor(2));
			Assert.AreEqual(4, tools.OwnerFor(4));

			tools.Tool = EditorTool.Unit;
			Assert.AreEqual(2, tools.OwnerFor(2));
			tools.Owner = 1;
			Assert.AreEqual(1, tools.OwnerFor(2));
		}

		[TestMethod]
		public void OwnerFor_IsWhatAClickPlaces()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools(TestData.Catalog()) { Tool = EditorTool.Building, Building = BuildingType.City, Owner = 5 };

			Assert.IsTrue(tools.Apply(document, new Point(1, 1)));
			Assert.AreEqual(tools.OwnerFor(document.PlayerCount), document.BuildingAt(new Point(1, 1)).Value.Owner);
		}

		[TestMethod]
		public void StepLife_WrapsAroundAtBothEnds()
		{
			var tools = new EditorTools(TestData.Catalog()) { Life = 10 };

			tools.StepLife(1);
			Assert.AreEqual(1, tools.Life, "10 raised wraps to 1");
			tools.StepLife(-1);
			Assert.AreEqual(10, tools.Life, "1 lowered wraps to 10");
			tools.StepLife(-1);
			Assert.AreEqual(9, tools.Life);
			tools.Life = 4;
			tools.StepLife(1);
			Assert.AreEqual(5, tools.Life);
		}
	}
}
