using System;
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
		[TestMethod]
		public void Defaults()
		{
			var tools = new EditorTools();

			Assert.AreEqual(EditorTool.Terrain, tools.Tool);
			Assert.AreEqual(0, tools.Terrain);
			Assert.AreEqual(0, tools.Building);
			Assert.AreEqual("Infantry", tools.Unit);
			Assert.AreEqual(1, tools.Owner);
			Assert.AreEqual(10, tools.Life);
			Assert.IsFalse(tools.IsStroking);
		}

		[TestMethod]
		public void Terrain_PaintsTheSelectedTerrain()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools { Terrain = 3 };

			Assert.IsTrue(tools.Apply(document, new Point(1, 1)));
			Assert.AreEqual(3, document.TerrainAt(new Point(1, 1)));
		}

		[TestMethod]
		public void Building_PlacesTheSelectedBuildingForTheOwner()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools { Tool = EditorTool.Building, Building = 4, Owner = 0 };

			Assert.IsTrue(tools.Apply(document, new Point(1, 1)));
			Assert.AreEqual(new PlacedBuilding(4, 0), document.BuildingAt(new Point(1, 1)));
		}

		[TestMethod]
		public void Unit_PlacesTheSelectedUnit_AndIsNeverNeutral()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools { Tool = EditorTool.Unit, Unit = "Mech", Owner = 0, Life = 4 };

			Assert.IsTrue(tools.Apply(document, new Point(1, 1)));
			Assert.AreEqual(new PlacedUnit("Mech", 1, 4), document.UnitAt(new Point(1, 1)));
		}

		[TestMethod]
		public void AnOwnerBeyondThePlayers_GoesToTheLastPlayer()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools { Tool = EditorTool.Unit, Owner = 4 };

			tools.Apply(document, new Point(1, 1));

			Assert.AreEqual(2, document.UnitAt(new Point(1, 1)).Value.Owner);
		}

		[TestMethod]
		public void Erase_RemovesWhatIsOnTop()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			var tools = new EditorTools { Tool = EditorTool.Erase };

			Assert.IsTrue(tools.Apply(document, new Point(0, 1)));
			Assert.IsNull(document.UnitAt(new Point(0, 1)));
		}

		[TestMethod]
		public void Life_IsKeptBetween1And10()
		{
			var tools = new EditorTools { Life = 0 };
			Assert.AreEqual(1, tools.Life);
			tools.Life = 11;
			Assert.AreEqual(10, tools.Life);
			tools.Life = 5;
			Assert.AreEqual(5, tools.Life);
		}

		[TestMethod]
		public void Unit_MustBeKnown()
		{
			var tools = new EditorTools();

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
			var tools = new EditorTools { Tool = EditorTool.Erase };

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
			var tools = new EditorTools();

			Assert.IsFalse(tools.Stroke(document, new Point(-1, 0)));
			Assert.IsFalse(tools.Stroke(document, new Point(4, 0)));
			Assert.IsFalse(tools.IsStroking);
		}

		[TestMethod]
		public void NextOwner_CyclesThroughNeutralAndPlayers_ForBuildings()
		{
			var tools = new EditorTools { Tool = EditorTool.Building, Owner = 0 };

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
			var tools = new EditorTools { Tool = EditorTool.Unit, Owner = 0 };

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
	}
}
