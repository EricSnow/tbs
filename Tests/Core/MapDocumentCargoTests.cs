using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Units that start a map aboard a carrier, in the map editor's document (#48).</summary>
	[TestClass]
	public class MapDocumentCargoTests
	{
		private static readonly Terrain[] TerrainTypes = GameData.CreateTerrains();
		private static readonly Point Carrier = new Point(1, 1);

		/// <summary>The two-player test map with player 1's Rig at (1, 1) carrying an Infantry and a Mech.</summary>
		private static MapDocument WithLoadedRig()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			document.PlaceUnit(Carrier, "Rig", 1, 10);
			document.LoadUnit(Carrier, "Infantry", 10);
			document.LoadUnit(Carrier, "Mech", 4);
			document.MarkSaved();
			return document;
		}

		[TestMethod]
		public void LoadUnit_AddsAfterTheUnitsAboard_ForTheCarriersOwner()
		{
			var document = MapDocumentTests.TwoPlayerDocument();
			Assert.AreEqual(0, document.CargoAt(new Point(3, 1)).Count);

			Assert.IsTrue(document.LoadUnit(new Point(3, 1), "Infantry", 10));
			Assert.IsTrue(document.LoadUnit(new Point(3, 1), "Mech", 6));

			CollectionAssert.AreEqual(
				new[] { new PlacedUnit("Infantry", 2, 10), new PlacedUnit("Mech", 2, 6) },
				document.CargoAt(new Point(3, 1)).ToArray());
			Assert.IsTrue(document.HasUnsavedChanges);
			Assert.AreEqual(2, document.Units.Count, "units aboard are not on the map");
		}

		[TestMethod]
		public void LoadUnit_LeavesWhetherItFitsToMapChecks()
		{
			var document = MapDocumentTests.TwoPlayerDocument();

			document.LoadUnit(new Point(3, 1), "Lander", 10);

			Assert.AreEqual("Lander", document.CargoAt(new Point(3, 1)).Single().Type, "a Tank can't carry, but MapChecks says so");
		}

		[TestMethod]
		public void LoadUnit_RejectsBadValues()
		{
			var document = MapDocumentTests.TwoPlayerDocument();

			Assert.ThrowsExactly<InvalidOperationException>(() => document.LoadUnit(new Point(1, 1), "Infantry", 10), "no unit there");
			Assert.ThrowsExactly<ArgumentException>(() => document.LoadUnit(new Point(0, 1), "Dragon", 10));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.LoadUnit(new Point(0, 1), "Infantry", 0));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.LoadUnit(new Point(0, 1), "Infantry", 11));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.LoadUnit(new Point(9, 1), "Infantry", 10));
			Assert.IsFalse(document.HasUnsavedChanges);
		}

		[TestMethod]
		public void PlaceUnit_OfTheSameType_KeepsTheCargo_WhichChangesOwnerWithIt()
		{
			var document = WithLoadedRig();

			Assert.IsTrue(document.PlaceUnit(Carrier, "Rig", 2, 5));

			CollectionAssert.AreEqual(
				new[] { new PlacedUnit("Infantry", 2, 10), new PlacedUnit("Mech", 2, 4) },
				document.CargoAt(Carrier).ToArray());
		}

		[TestMethod]
		public void PlaceUnit_OfAnotherType_ReplacesTheCargoToo()
		{
			var document = WithLoadedRig();

			Assert.IsTrue(document.PlaceUnit(Carrier, "Lander", 1, 10));

			Assert.AreEqual(0, document.CargoAt(Carrier).Count);
		}

		[TestMethod]
		public void Erase_RemovesTheLastUnitAboardFirst_ThenTheCarrier()
		{
			var document = WithLoadedRig();

			Assert.IsTrue(document.Erase(Carrier));
			CollectionAssert.AreEqual(new[] { new PlacedUnit("Infantry", 1, 10) }, document.CargoAt(Carrier).ToArray());
			Assert.IsTrue(document.HasUnsavedChanges);

			Assert.IsTrue(document.Erase(Carrier));
			Assert.AreEqual(0, document.CargoAt(Carrier).Count);
			Assert.AreEqual(new PlacedUnit("Rig", 1, 10), document.UnitAt(Carrier));

			Assert.IsTrue(document.Erase(Carrier));
			Assert.IsNull(document.UnitAt(Carrier));
			Assert.IsFalse(document.Erase(Carrier), "nothing left");

			document.PlaceUnit(Carrier, "Rig", 1, 10);
			Assert.AreEqual(0, document.CargoAt(Carrier).Count, "a new carrier starts empty");
		}

		[TestMethod]
		public void CanLoad_AppliesTheGamesBoardingRule_AfterTheUnitsAboard()
		{
			var document = WithLoadedRig(); // a Rig has room for 4 Infantry or Mechs

			Assert.AreEqual(BoardCheck.Allowed, document.CanLoad(Carrier, "Infantry"));
			Assert.AreEqual(BoardCheck.NotCarried, document.CanLoad(Carrier, "Tank"));
			document.LoadUnit(Carrier, "Infantry", 10);
			document.LoadUnit(Carrier, "Mech", 10);
			Assert.AreEqual(BoardCheck.NoRoom, document.CanLoad(Carrier, "Infantry"));

			Assert.AreEqual(BoardCheck.NotCarried, document.CanLoad(new Point(2, 1), "Infantry"), "no unit there");
			Assert.AreEqual(BoardCheck.NotCarried, document.CanLoad(new Point(0, 1), "Infantry"), "an Infantry carries nothing");
			Assert.ThrowsExactly<ArgumentException>(() => document.CanLoad(Carrier, "Dragon"));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => document.CanLoad(new Point(9, 9), "Infantry"));
		}

		[TestMethod]
		public void Resize_RemovesAndCountsTheUnitsAboard()
		{
			var document = WithLoadedRig();
			document.Resize(6, 6);
			document.PlaceUnit(new Point(5, 5), "Rig", 1, 10);
			document.LoadUnit(new Point(5, 5), "Infantry", 10);

			Assert.AreEqual((2, 0), document.RemovedByResize(5, 5), "the Rig and its Infantry");
			document.Resize(5, 5);
			document.Resize(6, 6);
			document.PlaceUnit(new Point(5, 5), "Rig", 1, 10);

			Assert.AreEqual(0, document.CargoAt(new Point(5, 5)).Count);
			Assert.AreEqual(2, document.CargoAt(Carrier).Count, "inside the new size");
		}

		[TestMethod]
		public void SetPlayerCount_RemovesAndCountsTheUnitsAboard()
		{
			var document = WithLoadedRig();
			document.PlaceUnit(Carrier, "Rig", 2, 10);

			Assert.AreEqual((4, 1), document.RemovedWithPlayerCount(1), "the Tank, the Rig and its two units");
			document.SetPlayerCount(1);
			document.SetPlayerCount(2);
			document.PlaceUnit(Carrier, "Rig", 2, 10);

			Assert.AreEqual(0, document.CargoAt(Carrier).Count);
		}

		[TestMethod]
		public void ToMap_PutsTheUnitsAboard_ReadyToMove()
		{
			var map = WithLoadedRig().ToMap(TerrainTypes, (index, colour) => new Player(index + 1, colour));

			var rig = map.Units.Single(u => u.Type == "Rig");
			CollectionAssert.AreEqual(new[] { "Infantry", "Mech" }, rig.Cargo.Select(u => u.Type).ToArray());
			Assert.AreEqual(40, rig.Cargo[1].Life);
			Assert.IsTrue(rig.Cargo.All(u => u.Position == rig.Position && u.Player == rig.Player && !u.Moved));
			Assert.AreEqual(3, map.Units.Count, "units aboard are not on the map");
			Assert.AreEqual(4, map.Players[0].Units.Count, "but they are the player's");
		}

		[TestMethod]
		public void ToMap_LeavesOutUnitsThatCantBoard()
		{
			var document = WithLoadedRig();
			document.LoadUnit(Carrier, "Tank", 10);

			var map = document.ToMap(TerrainTypes, (index, colour) => new Player(index + 1, colour));

			var rig = map.Units.Single(u => u.Type == "Rig");
			CollectionAssert.AreEqual(new[] { "Infantry", "Mech" }, rig.Cargo.Select(u => u.Type).ToArray());
			Assert.IsFalse(map.Players[0].Units.Any(u => u.Type == "Tank"));
		}

		[TestMethod]
		public void ToLines_ListsTheUnitsAboardAfterTheirCarrier_AndReadsBack()
		{
			var document = WithLoadedRig();

			var lines = document.ToLines();

			CollectionAssert.AreEqual(
				new[] { "1,0,1,Infantry,10", "1,1,1,Rig,10", "1,1,1,Infantry,10,aboard", "1,1,1,Mech,4,aboard", "1,3,2,Tank,7" },
				lines.SkipWhile(l => !l.StartsWith("# Units")).Skip(2).ToArray());
			var map = Map.Parse("reloaded", lines, TerrainTypes, TestData.Catalog(), (index, version) => new Player(index + 1, version));
			CollectionAssert.AreEqual(lines.ToArray(), MapDocument.FromMap(map, TerrainTypes).ToLines().ToArray());
		}

		[TestMethod]
		public void FromMap_CopiesTheUnitsAboard()
		{
			var map = WithLoadedRig().ToMap(TerrainTypes, (index, colour) => new Player(index + 1, colour));

			var document = MapDocument.FromMap(map, TerrainTypes);

			CollectionAssert.AreEqual(
				new[] { new PlacedUnit("Infantry", 1, 10), new PlacedUnit("Mech", 1, 4) },
				document.CargoAt(Carrier).ToArray());
			Assert.AreEqual(0, document.CargoAt(new Point(0, 1)).Count);
		}
	}
}
