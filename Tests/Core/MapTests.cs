using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class MapTests
	{
		/// <summary>A small valid map: 4x3, two players, a road, a city each, two units.</summary>
		internal static List<string> TwoPlayerMap() => new List<string>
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
			"# Terrain",
			"0110",
			"0230",
			"6bdc",
			"# Buildings",
			"0,0,1,0",
			"2,0,0,1",
			"0,3,2,2",
			"# Units",
			"1,0,1,Infantry,10",
			"1,3,2,Tank,7",
		};

		private static Map Parse(IEnumerable<string> lines) =>
			Map.Parse("test", lines, GameData.CreateTerrains(), TestData.Catalog(), (index, version) => new Player(index + 1, version));

		private static void AssertInvalid(IEnumerable<string> lines, string expectedMessagePart)
		{
			var e = Assert.ThrowsExactly<InvalidDataException>(() => Parse(lines));
			Assert.IsTrue(e.Message.Contains(expectedMessagePart), e.Message);
		}

		private static List<string> With(Action<List<string>> change)
		{
			var lines = TwoPlayerMap();
			change(lines);
			return lines;
		}

		[TestMethod]
		public void Parse_ReadsTheHeaderPlayersTerrainBuildingsAndUnits()
		{
			var map = Parse(TwoPlayerMap());

			Assert.AreEqual("Test map", map.Name);
			Assert.AreEqual(4, map.Width);
			Assert.AreEqual(3, map.Height);
			Assert.AreEqual(2, map.Players.Length);
			Assert.AreEqual(1, map.Players[0].Number);
			Assert.AreEqual(2, map.Players[1].Version);

			Assert.AreEqual("Plains", map.Terrains[0, 0].Type);
			Assert.AreEqual("Road", map.Terrains[0, 1].Type);
			Assert.AreEqual("Wood", map.Terrains[1, 1].Type);
			Assert.AreEqual("Mountain", map.Terrains[1, 2].Type);
			Assert.AreEqual("Sea", map.Terrains[2, 0].Type);
			Assert.AreEqual("Rough Sea", map.Terrains[2, 1].Type);
			Assert.AreEqual("Reef", map.Terrains[2, 2].Type);
			Assert.AreEqual("Mist", map.Terrains[2, 3].Type);

			Assert.AreEqual(BuildingType.Headquarter, map.Buildings[0, 0].Type);
			Assert.AreSame(map.Players[0], map.Buildings[0, 0].Player);
			Assert.AreSame(map.Buildings[0, 0], map.Players[0].Headquarter);
			Assert.AreEqual(BuildingType.City, map.Buildings[2, 0].Type);
			Assert.IsNull(map.Buildings[2, 0].Player, "player 0 = neutral");
			Assert.AreEqual(BuildingType.Factory, map.Buildings[0, 3].Type);

			Assert.AreEqual(2, map.Units.Count);
			var infantry = map.Units[0];
			Assert.AreEqual("Infantry", infantry.Type);
			Assert.AreEqual(new Point(0, 1), infantry.Position, "lines are y,x");
			Assert.AreEqual(100, infantry.Life);
			Assert.AreEqual(70, map.Units[1].Life, "life is given in hit points");
			Assert.AreSame(map.Players[1], map.Units[1].Player);
		}

		[TestMethod]
		public void Parse_PassesTheSlotIndexAndVersionToTheFactory()
		{
			var lines = With(l => { l[5] = "0"; l[6] = "3"; l[7] = "4"; });
			var calls = new List<Tuple<int, int>>();

			var map = Map.Parse("test", lines, GameData.CreateTerrains(), TestData.Catalog(), (index, version) =>
			{
				calls.Add(Tuple.Create(index, version));
				return new Player(index + 1, version);
			});

			Assert.AreEqual(2, map.Players.Length, "unused slots are skipped");
			CollectionAssert.AreEqual(new[] { Tuple.Create(0, 3), Tuple.Create(1, 4) }, calls);
		}

		[TestMethod]
		public void ShippedMaps_AllLoad()
		{
			var files = Directory.GetFiles(TestData.MapsDirectory, "*.txt");
			Assert.AreEqual(6, files.Length);
			foreach (var file in files)
			{
				var map = Parse(File.ReadLines(file));
				Assert.IsTrue(map.Width > 0 && map.Height > 0, file);
				var players = Path.GetFileNameWithoutExtension(file) == "1W2 - Four Corners" ? 4 : 2;
				Assert.AreEqual(players, map.Players.Length, file);
			}
		}

		[TestMethod]
		public void ShippedMaps_TitlesMatchTheirFileNames()
		{
			// The editor keeps them the same, and saving a map renames its file to its title.
			foreach (var file in Directory.GetFiles(TestData.MapsDirectory, "*.txt"))
				Assert.AreEqual(Path.GetFileNameWithoutExtension(file), Parse(File.ReadLines(file)).Name, file);
		}

		[TestMethod]
		public void Parse_IncompleteHeader() =>
			AssertInvalid(TwoPlayerMap().Take(6), "header is incomplete");

		[TestMethod]
		public void Parse_SizeNotPositive() =>
			AssertInvalid(With(l => l[3] = "0"), "size must be positive");

		[TestMethod]
		public void Parse_TooFewRows() =>
			AssertInvalid(With(l => l[4] = "20"), "fewer terrain rows");

		[TestMethod]
		public void Parse_NoPlayers() =>
			AssertInvalid(With(l => { l[5] = "0"; l[6] = "0"; }), "no players");

		[TestMethod]
		[DataRow("6")]
		[DataRow("-1")]
		public void Parse_PlayerColourOutOfRange(string colour) =>
			AssertInvalid(With(l => l[6] = colour), $"Player 2 has colour {colour}, but colours go from 1 to 5.");

		[TestMethod]
		public void Parse_PlayerColourAtTheLimit_IsKept() =>
			Assert.AreEqual(5, Parse(With(l => l[6] = "5")).Players[1].Version);

		[TestMethod]
		public void Parse_RowTooShort() =>
			AssertInvalid(With(l => l[11] = "02"), "Terrain row 2 is shorter");

		[TestMethod]
		public void Parse_UnknownTerrain() =>
			AssertInvalid(With(l => l[10] = "0z10"), "Unknown terrain 'z' at row 1");

		[TestMethod]
		public void Parse_EntityOutsideTheMap() =>
			AssertInvalid(With(l => l.Add("5,0,1,1")), "outside the map");

		[TestMethod]
		public void Parse_EntityWithUnknownPlayer() =>
			AssertInvalid(With(l => l.Add("2,2,3,1")), "unknown player");

		[TestMethod]
		public void Parse_UnitWithoutOwner() =>
			AssertInvalid(With(l => l.Add("2,2,0,Infantry,10")), "no owner");

		[TestMethod]
		public void Parse_UnknownUnit() =>
			AssertInvalid(With(l => l.Add("2,2,1,Dragon,10")), "Unknown unit type \"Dragon\"");

		[TestMethod]
		public void Parse_UnknownBuilding() =>
			AssertInvalid(With(l => l.Add("2,2,1,9")), "Unknown building type");

		[TestMethod]
		[DataRow("0")]
		[DataRow("-1")]
		[DataRow("11")]
		[DataRow("300000000")] // would overflow once turned into tenths
		public void Parse_UnitLifeOutOfRange(string life) =>
			AssertInvalid(With(l => l.Add("2,2,1,Infantry," + life)), "life must be from 1 to 10: 2,2,1,Infantry," + life);

		[TestMethod]
		public void Parse_UnitAboardWithLifeOutOfRange() =>
			AssertInvalid(WithRig("1,1,1,Infantry,0,aboard"), "life must be from 1 to 10: 1,1,1,Infantry,0,aboard");

		[TestMethod]
		public void Parse_UnitLifeAtTheLimits_IsKept()
		{
			var map = Parse(With(l => l.Add("2,2,1,Infantry,1")));

			Assert.AreEqual(10, map.Units.Single(u => u.Position == new Point(2, 2)).Life);
			Assert.AreEqual(100, map.Units.Single(u => u.Type == "Infantry" && u.Position == new Point(0, 1)).Life);
		}

		[TestMethod]
		public void Parse_TwoUnitsOnATile() =>
			AssertInvalid(With(l => l.Add("1,0,2,Tank,10")), "already a unit on this tile: 1,0,2,Tank,10");

		[TestMethod]
		public void Parse_TwoBuildingsOnATile() =>
			AssertInvalid(With(l => l.Add("2,0,1,2")), "already a building on this tile: 2,0,1,2");

		[TestMethod]
		public void Parse_BadNumber_IsWrappedWithTheMapName() =>
			AssertInvalid(With(l => l[3] = "four"), "The map \"test\" is not valid");

		[TestMethod]
		public void Parse_IgnoresLinesThatAreNotEntities()
		{
			var map = Parse(With(l => l.Add("not,an entity")));

			Assert.AreEqual(2, map.Units.Count);
		}

		/// <summary>The test map with player 1's Rig at column 2, row 2, then <paramref name="more"/> lines.</summary>
		private static List<string> WithRig(params string[] more) =>
			With(l => { l.Add("1,1,1,Rig,10"); l.AddRange(more); });

		[TestMethod]
		public void Parse_PutsUnitsAboardTheirCarrier_InOrder_ReadyToMove()
		{
			var map = Parse(WithRig("1,1,1,Infantry,10,aboard", "1,1,1,Mech,5, aboard "));

			Assert.AreEqual(3, map.Units.Count, "units aboard are not on the map");
			var rig = map.Units.Single(u => u.Type == "Rig");
			CollectionAssert.AreEqual(new[] { "Infantry", "Mech" }, rig.Cargo.Select(u => u.Type).ToArray());
			Assert.AreEqual(50, rig.Cargo[1].Life);
			Assert.IsTrue(rig.Cargo.All(u => u.Carrier == rig && u.Position == rig.Position && !u.Moved));
			Assert.AreEqual(4, map.Players[0].Units.Count, "but they are the player's");
		}

		[TestMethod]
		public void Parse_UnitsAboard_MayComeBeforeTheirCarrier()
		{
			var map = Parse(With(l => l.InsertRange(l.IndexOf("# Units") + 1, new[] { "1,1,1,Mech,10,aboard", "1,1,1,Rig,10" })));

			Assert.AreEqual("Mech", map.Units.Single(u => u.Type == "Rig").Cargo.Single().Type);
		}

		[TestMethod]
		public void Parse_UnitAboardWithoutACarrier() =>
			AssertInvalid(With(l => l.Add("1,1,1,Infantry,10,aboard")), "no unit on this tile to carry");

		[TestMethod]
		public void Parse_UnitAboardACarrierThatDoesntCarryIt() =>
			AssertInvalid(With(l => l.Add("1,3,2,Infantry,10,aboard")), "Tank: this unit can't be aboard");

		[TestMethod]
		public void Parse_UnitAboardAnotherPlayersCarrier() =>
			AssertInvalid(WithRig("1,1,2,Infantry,10,aboard"), "Rig: this unit can't be aboard");

		[TestMethod]
		public void Parse_UnitAboardAFullCarrier() =>
			AssertInvalid(WithRig(Enumerable.Repeat("1,1,1,Infantry,10,aboard", 5).ToArray()), "Rig: this unit can't be aboard (type, room or player): 1,1,1,Infantry,10,aboard");

		[TestMethod]
		public void Parse_IgnoresSixFieldLinesThatAreNotAboard()
		{
			var map = Parse(WithRig("1,1,1,Infantry,10,beside"));

			Assert.AreEqual(0, map.Units.Single(u => u.Type == "Rig").Cargo.Count);
			Assert.AreEqual(3, map.Units.Count);
		}
	}
}
