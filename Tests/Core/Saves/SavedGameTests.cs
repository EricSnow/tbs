using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Saves;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core.Saves
{
	/// <summary>Saving a game and loading it back (#95).</summary>
	[TestClass]
	public class SavedGameTests
	{
		private static readonly Terrain[] TerrainTypes = GameData.CreateTerrains();

		private static string Save(GameSession session) => SavedGameJson.Write(SavedGameWriter.Write(session, TerrainTypes));

		private static GameSession Load(string json) => Load(SavedGameJson.Read(json));

		private static GameSession Load(SavedGame saved) =>
			SavedGameLoader.Load(saved, TerrainTypes, TestData.Catalog(), DecisionFactory.CreateDefault());

		/// <summary>
		/// A game in the middle of player 1's turn with something of everything: cargo,
		/// damaged, defending, moved and veteran units, a neutral mark, a taken
		/// headquarters, teams and a player who is out.
		/// </summary>
		private static GameSession GameWithEverything()
		{
			var red = new Player(1, 4, 12300) { Team = Team.Eagles };
			var blue = new PlayerAI(2, 2, 4500) { Team = Team.Wolves };
			var green = new PlayerAI(3, 1, 700) { Team = Team.Wolves };
			var board = new Board(8, 6, red, blue, green).Set(0, 5, "Sea").Set(1, 5, "Reef").Set(2, 5, "Beach").Set(7, 0, "Mountain");
			board.AddBuilding(BuildingType.Headquarter, red, 0, 0);
			board.AddBuilding(BuildingType.Headquarter, blue, 7, 5);
			var greenHeadquarters = board.AddBuilding(BuildingType.Headquarter, green, 7, 1);
			var city = board.AddBuilding(BuildingType.City, blue, 3, 3);
			board.AddBuilding(BuildingType.Factory, blue, 6, 5);
			board.AddBuilding(BuildingType.Airport, null, 4, 0);

			var lander = board.AddUnit("Lander", red, 2, 5);
			var capturer = board.AddUnit("Infantry", red, 3, 3);
			var second = board.AddUnit("Infantry", red, 7, 1);
			var veteran = board.AddUnit("Tank", blue, 5, 4);
			veteran.Restore(veteran.Life, veteran.Ammo, veteran.Gas, false, false, 2);
			board.AddUnit("Infantry", green, 1, 1);
			foreach (var type in new[] { "Tank", "Infantry" })
				board.Catalog.Create(type, red, lander.Position).BoardAtStart(lander);

			var session = board.Session();
			lander.Cargo[0].Life = 35;
			capturer.Capture(city);
			second.Capture(greenHeadquarters);
			second.Capture(greenHeadquarters);
			board.AddUnit("Artillery", red, 5, 2).Attack(board.Units.Single(u => u.Type == "Tank"), board.Battlefield);
			lander.Defend();
			blue.BoughtCaptureUnitThisTurn = true;
			Assert.IsFalse(session.CheckForGameOver());
			return session;
		}

		[TestMethod]
		public void SavingAndLoading_KeepsTheWholeGame()
		{
			var session = GameWithEverything();

			var loaded = Load(Save(session));

			Assert.AreEqual(GameDescription.Of(session), GameDescription.Of(loaded));
		}

		[TestMethod]
		public void TheTestGame_HasSomethingOfEverything()
		{
			var session = GameWithEverything();

			Assert.AreEqual(2, session.Units.Single(u => u.Type == "Lander").Cargo.Count);
			Assert.IsTrue(session.Units.Any(u => u.Defending));
			Assert.IsTrue(session.Units.Any(u => u.Moved));
			Assert.IsTrue(session.Units.Any(u => !u.Moved));
			Assert.IsTrue(session.Units.Any(u => u.Life < Unit.MaxLife));
			Assert.IsTrue(session.Units.Any(u => u.Ammo != u.Definition.Ammo));
			Assert.IsTrue(session.Players[2].Defeated);
			CollectionAssert.AreEqual(new[] { Team.Eagles, Team.Wolves, Team.Wolves }, session.Players.Select(p => p.Team).ToArray());
			Assert.AreSame(session.Players[1], session.Players[1].Headquarter.HomePlayer);
			Assert.AreSame(session.Players[0], session.Players[2].Headquarter.Player);
			Assert.AreSame(session.Players[0], session.Buildings[3, 3].NeutralizedBy);
		}

		[TestMethod]
		public void SavingALoadedGame_WritesTheSameFile()
		{
			var json = Save(GameWithEverything());

			Assert.AreEqual(json, Save(Load(json)));
		}

		[TestMethod]
		public void Loading_DoesntPayTheCurrentPlayerAgain()
		{
			var session = GameWithEverything();
			var money = session.Players[0].Money;

			var loaded = Load(Save(session));

			Assert.AreEqual(money, loaded.Players[0].Money);
		}

		/// <summary>
		/// On the bundled maps, player 1 only ends their turns. A game saved and loaded
		/// every day must go exactly like the original, so nothing the AI uses is lost.
		/// </summary>
		[TestMethod]
		[DataRow("0 - Testmap")]
		[DataRow("1C1 - It's war!")]
		[DataRow("1C2 - Gunfighter!")]
		[DataRow("1C3 - Air ace!")]
		[DataRow("1W1 - Spann Island")]
		[DataRow("1W2 - Four Corners")]
		public void ALoadedGame_GoesOnLikeTheOriginal(string mapName)
		{
			var map = Map.Parse(mapName, File.ReadLines(Path.Combine(TestData.MapsDirectory, mapName + ".txt")), TerrainTypes, TestData.Catalog(),
				(index, version) => index == 0 ? new Player(1, version) : new PlayerAI(index + 1, version));
			var original = new GameSession(map);
			var loaded = Load(Save(original));

			for (var day = 1; day <= 12 && !original.IsGameOver; ++day)
			{
				original.EndTurn();
				loaded.EndTurn();

				Assert.AreEqual(GameDescription.Of(original), GameDescription.Of(loaded), $"after day {day}");
				if (loaded.CanSave)
					loaded = Load(Save(loaded));
			}
		}

		[TestMethod]
		public void Saving_DuringAnAITurn_IsRefused()
		{
			var board = new Board(5, 5, new PlayerAI(1, 1), new Player(2, 2));
			var session = board.Session();

			Assert.IsFalse(session.CanSave);
			Assert.ThrowsExactly<InvalidOperationException>(() => SavedGameWriter.Write(session, TerrainTypes));
		}

		[TestMethod]
		public void Saving_AFinishedGame_IsRefused()
		{
			var red = new Player(1, 1);
			var board = new Board(5, 5, red, new Player(2, 2));
			board.AddUnit("Infantry", red, 0, 0);
			var session = board.Session();
			Assert.IsTrue(session.CanSave);

			Assert.IsTrue(session.CheckForGameOver());

			Assert.IsFalse(session.CanSave);
		}

		/// <summary>Two units on one tile, which a bug in the rules allows (#110), don't make a save unusable.</summary>
		[TestMethod]
		public void Loading_TwoUnitsOnOneTile_IsAllowed()
		{
			var red = new Player(1, 1);
			var board = new Board(5, 5, red, new Player(2, 2));
			board.AddUnit("Infantry", red, 2, 2);
			board.AddUnit("Tank", red, 2, 2);

			Assert.AreEqual(2, Load(Save(board.Session())).Units.Count);
		}

		[TestMethod]
		[DataRow("")]
		[DataRow("not JSON")]
		[DataRow("[]")]
		[DataRow("{}")]
		[DataRow("{ \"version\": \"1\" }")]
		[DataRow("{ \"version\": 0 }")]
		[DataRow("{ \"version\": 1.5 }")]
		[DataRow("{ \"version\": 1 }")]
		[DataRow("{ \"version\": 1, \"day\": \"Monday\" }")]
		public void Reading_SomethingElse_IsRefused(string json)
		{
			var e = Assert.ThrowsExactly<InvalidDataException>(() => SavedGameJson.Read(json));

			StringAssert.StartsWith(e.Message, "This saved game is not valid:");
		}

		[TestMethod]
		public void Reading_AFileFromANewerVersion_SaysSo()
		{
			var json = "{ \"version\": " + (SavedGame.CurrentVersion + 1) + ", \"somethingNew\": true }";

			var e = Assert.ThrowsExactly<InvalidDataException>(() => SavedGameJson.Read(json));

			Assert.AreEqual("This saved game was made by a newer version of TBS.", e.Message);
		}

		/// <summary>A small valid save: a Lander with an Infantry aboard, and an enemy Tank.</summary>
		private static SavedGame SmallSave() => new SavedGame(
			SavedGame.CurrentVersion, "Island", 3, 1,
			new[] { new SavedPlayer(1, 1000, false, false, null), new SavedPlayer(2, 2000, true, false, null) },
			new[] { "600", "000" },
			new[] { new SavedBuilding("Headquarter", 1, 0, 1, 1, 0) },
			new[]
			{
				new SavedUnit("Lander", 1, 0, 0, 100, 0, 50, false, false, new[] { 1 }),
				new SavedUnit("Infantry", 1, 0, 0, 80, -1, 50, false, false, Array.Empty<int>()),
				new SavedUnit("Tank", 2, 2, 1, 60, 5, 50, false, true, Array.Empty<int>()),
			},
			new[] { 2, 0 });

		[TestMethod]
		public void Loading_TheSmallSave_Works()
		{
			var session = Load(SmallSave());

			Assert.AreEqual(3, session.Turn);
			CollectionAssert.AreEqual(new[] { "Tank", "Lander" }, session.Units.Select(u => u.Type).ToArray());
			Assert.AreEqual(80, session.Units[1].Cargo.Single().Life);
			Assert.IsFalse(session.Units[1].Cargo.Single().Moved);
		}

		[TestMethod]
		public void AGameOnAMapThatLimitsUnits_KeepsTheLimit()
		{
			var red = new Player(1, 1);
			var board = new Board(5, 5, red, new Player(2, 2)) { Catalog = TestData.Catalog().AllowingOnly(new[] { "Infantry", "Tank" }) };
			board.AddBuilding(BuildingType.Factory, red, 1, 1);
			var session = board.Session();

			var loaded = Load(Save(session));

			Assert.AreEqual(GameDescription.Of(session), GameDescription.Of(loaded));
			CollectionAssert.AreEqual(new[] { "Infantry", "Tank", GameSession.ActionCancel }, loaded.MenuForTile(new Point(1, 1)).Actions.ToArray());
		}

		[TestMethod]
		public void Loading_AVersion1File_AllowsEveryUnit_WithoutFog()
		{
			var json = JsonNode.Parse(SavedGameJson.Write(SmallSave())).AsObject();
			json["version"] = 1;
			Assert.IsTrue(json.Remove("allowedUnits"), "version 1 didn't have it");
			Assert.IsTrue(json.Remove("fog"), "nor this");

			var loaded = Load(json.ToJsonString());

			Assert.IsTrue(loaded.Catalog.AllowsEverything);
			Assert.IsFalse(loaded.IsFoggy);
		}

		[TestMethod]
		public void Loading_AVersion2File_IsWithoutFog()
		{
			var json = JsonNode.Parse(SavedGameJson.Write(SmallSave() with { Fog = true })).AsObject();
			json["version"] = 2;
			Assert.IsTrue(json.Remove("fog"), "version 2 didn't have it");

			Assert.IsFalse(Load(json.ToJsonString()).IsFoggy);
		}

		[TestMethod]
		public void Loading_AVersion3File_HasNoVeterans()
		{
			var json = JsonNode.Parse(SavedGameJson.Write(SmallSave())).AsObject();
			json["version"] = 3;
			foreach (var unit in json["units"].AsArray())
				Assert.IsTrue(unit.AsObject().Remove("rank"), "version 3 didn't have it");

			var loaded = Load(json.ToJsonString());

			Assert.IsTrue(loaded.Players.SelectMany(p => p.Units).All(u => u.Rank == 0));
		}

		[TestMethod]
		public void Loading_AVersion4File_HasNoMatchRules()
		{
			var json = JsonNode.Parse(SavedGameJson.Write(SmallSave() with { DayLimit = 15, CaptureLimit = 20 })).AsObject();
			json["version"] = 4;
			Assert.IsTrue(json.Remove("dayLimit"), "version 4 didn't have it");
			Assert.IsTrue(json.Remove("captureLimit"), "nor this");

			Assert.AreEqual(MatchRules.None, Load(json.ToJsonString()).Rules);
		}

		[TestMethod]
		[DataRow(null, null)]
		[DataRow(3, null)]
		[DataRow(null, 12)]
		[DataRow(15, 20)]
		public void SavingAndLoading_KeepsTheMatchRules(int? dayLimit, int? captureLimit)
		{
			var red = new Player(1, 1);
			var board = new Board(5, 5, red, new Player(2, 2));
			board.AddUnit("Infantry", red, 1, 1);
			var rules = new MatchRules(dayLimit, captureLimit);
			var session = new GameSession(board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog) { Rules = rules };

			var json = Save(session);

			StringAssert.Contains(json, $"\"dayLimit\": {dayLimit?.ToString() ?? "null"}");
			StringAssert.Contains(json, $"\"captureLimit\": {captureLimit?.ToString() ?? "null"}");
			var loaded = Load(json);
			Assert.AreEqual(rules, loaded.Rules);
			Assert.AreEqual(GameDescription.Of(session), GameDescription.Of(loaded));
		}

		[TestMethod]
		public void ALoadedGame_EndsAtItsDayLimit()
		{
			var session = Load(SmallSave() with { DayLimit = 3 });

			session.EndTurn();

			Assert.IsTrue(session.IsGameOver);
			StringAssert.StartsWith(session.GameOverMessage, "Day limit reached:");
		}

		[TestMethod]
		public void ALoadedGame_IsWonAtItsCaptureLimit()
		{
			var session = Load(SmallSave() with { CaptureLimit = 1 });

			Assert.IsTrue(session.CheckForGameOver(), "player 1 owns the headquarters");

			Assert.AreEqual("Capture limit reached: Player 1 wins, with 1 buildings.", session.GameOverMessage);
		}

		[TestMethod]
		public void SavingAndLoading_KeepsTheRanks()
		{
			var red = new Player(1, 1);
			var board = new Board(5, 5, red, new Player(2, 2));
			var veteran = board.AddUnit("Tank", red, 1, 1);
			veteran.Restore(veteran.Life, veteran.Ammo, veteran.Gas, false, false, 3);
			board.AddUnit("Infantry", red, 2, 2);

			var json = Save(board.Session());

			StringAssert.Contains(json, "\"rank\": 3");
			CollectionAssert.AreEqual(new[] { 3, 0 }, Load(json).Players[0].Units.Select(u => u.Rank).ToArray());
		}

		[TestMethod]
		public void Loading_ARankAboveTheHighest_GivesTheHighest()
		{
			// Ranks.json may have been changed since the game was saved.
			var saved = SmallSave();
			saved = saved with { Units = saved.Units.Select(u => u with { Rank = 9 }).ToList() };

			var loaded = Load(saved);

			Assert.IsTrue(loaded.Players.SelectMany(p => p.Units).All(u => u.Rank == 3));
		}

		[TestMethod]
		[DataRow(true)]
		[DataRow(false)]
		public void SavingAndLoading_KeepsWhetherThereIsFog(bool fog)
		{
			var red = new Player(1, 1);
			var board = new Board(5, 5, red, new Player(2, 2));
			board.AddUnit("Infantry", red, 1, 1);
			var session = new GameSession(board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog) { IsFoggy = fog };

			var json = Save(session);

			StringAssert.Contains(json, $"\"fog\": {(fog ? "true" : "false")}");
			var loaded = Load(json);
			Assert.AreEqual(fog, loaded.IsFoggy);
			Assert.AreEqual(GameDescription.Of(session), GameDescription.Of(loaded));
		}

		private static IEnumerable<object[]> InvalidSaves()
		{
			static object[] Case(string problem, Func<SavedGame, SavedGame> change) => new object[] { problem, change };
			static SavedGame WithPlayer(SavedGame s, int index, Func<SavedPlayer, SavedPlayer> change) =>
				s with { Players = s.Players.Select((p, i) => i == index ? change(p) : p).ToList() };
			static SavedGame WithBuilding(SavedGame s, Func<SavedBuilding, SavedBuilding> change) =>
				s with { Buildings = s.Buildings.Select(change).ToList() };
			static SavedGame WithUnit(SavedGame s, int index, Func<SavedUnit, SavedUnit> change) =>
				s with { Units = s.Units.Select((u, i) => i == index ? change(u) : u).ToList() };

			yield return Case("the map's name is missing", s => s with { Map = null });
			yield return Case("a player is missing", s => s with { Players = null });
			yield return Case("a player is missing", s => WithPlayer(s, 1, p => null));
			yield return Case("a terrain row is missing", s => s with { Terrain = new[] { "600", null } });
			yield return Case("a building is missing", s => s with { Buildings = null });
			yield return Case("a unit is missing", s => WithUnit(s, 2, u => null));
			yield return Case("a unit is missing", s => WithUnit(s, 2, u => u with { Cargo = null }));
			yield return Case("the units on the map are missing", s => s with { UnitsOnMap = null });

			yield return Case("the day must be 1 or more", s => s with { Day = 0 });
			yield return Case("the day limit must be 1 or more", s => s with { Day = 1, DayLimit = 0 });
			yield return Case("the day is past the day limit", s => s with { DayLimit = 2 });
			yield return Case("the capture limit must be 1 or more", s => s with { CaptureLimit = 0 });
			yield return Case("1 to 4 players", s => s with { Players = Array.Empty<SavedPlayer>() });
			yield return Case("1 to 4 players", s => s with { Players = Enumerable.Repeat(s.Players[0], 5).ToList() });
			yield return Case("the current player doesn't exist", s => s with { CurrentPlayer = 0 });
			yield return Case("the current player doesn't exist", s => s with { CurrentPlayer = 3 });
			yield return Case("must be a human", s => s with { CurrentPlayer = 2 });
			yield return Case("must be a human", s => WithPlayer(s, 0, p => p with { DefeatReason = "Lost." }));
			yield return Case("player 2 has an unknown colour", s => WithPlayer(s, 1, p => p with { Colour = 0 }));
			yield return Case("player 2 has an unknown colour", s => WithPlayer(s, 1, p => p with { Colour = 6 }));

			yield return Case("player 1 is on an unknown team \"Foxes\"", s => WithPlayer(s, 0, p => p with { Team = "Foxes" }));
			yield return Case("player 2 is on an unknown team \"1\"", s => WithPlayer(s, 1, p => p with { Team = "1" }));

			yield return Case("the map is empty", s => s with { Terrain = Array.Empty<string>() });
			yield return Case("the map is empty", s => s with { Terrain = new[] { "", "" } });
			yield return Case("must all be as long", s => s with { Terrain = new[] { "600", "00" } });
			yield return Case("unknown terrain 'z' at 1, 1", s => s with { Terrain = new[] { "600", "0z0" } });

			yield return Case("unknown building \"Castle\"", s => WithBuilding(s, b => b with { Type = "Castle" }));
			yield return Case("3, 0 is outside the map", s => WithBuilding(s, b => b with { X = 3 }));
			yield return Case("there is no player 3", s => WithBuilding(s, b => b with { Owner = 3 }));
			yield return Case("there is no player -1", s => WithBuilding(s, b => b with { HomePlayer = -1 }));
			yield return Case("there is no player 3", s => WithBuilding(s, b => b with { NeutralizedBy = 3 }));
			yield return Case("two buildings at 1, 0", s => s with { Buildings = new[] { s.Buildings[0], s.Buildings[0] } });

			yield return Case("unknown unit \"Dragon\"", s => WithUnit(s, 2, u => u with { Type = "Dragon" }));
			yield return Case("unknown unit", s => WithUnit(s, 2, u => u with { Type = null }));
			yield return Case("belongs to nobody", s => WithUnit(s, 2, u => u with { Owner = 0 }));
			yield return Case("there is no player 3", s => WithUnit(s, 2, u => u with { Owner = 3 }));
			yield return Case("2, 2 is outside the map", s => WithUnit(s, 2, u => u with { Y = 2 }));
			yield return Case("life from 1 to 100", s => WithUnit(s, 2, u => u with { Life = 0 }));
			yield return Case("life from 1 to 100", s => WithUnit(s, 2, u => u with { Life = 101 }));
			yield return Case("the Tank at 2, 1 must have a rank of 0 or more", s => WithUnit(s, 2, u => u with { Rank = -1 }));

			yield return Case("unknown allowed unit \"Dragon\"", s => s with { AllowedUnits = new[] { "Infantry", "Dragon" } });
			yield return Case("unknown allowed unit", s => s with { AllowedUnits = new string[] { null } });

			yield return Case("once on the map or aboard", s => s with { UnitsOnMap = new[] { 0 } });
			yield return Case("once on the map or aboard", s => s with { UnitsOnMap = new[] { 0, 1, 2 } });
			yield return Case("once on the map or aboard", s => s with { UnitsOnMap = new[] { 0, 3 } });
			yield return Case("can't carry units", s => WithUnit(s with { UnitsOnMap = new[] { 2 } }, 1, u => u with { Cargo = new[] { 0 } }));
			yield return Case("the Lander can't carry the Infantry", s => WithUnit(s, 1, u => u with { Owner = 2 }));
		}

		[TestMethod]
		[DynamicData(nameof(InvalidSaves))]
		public void Loading_ASaveThatMakesNoSense_SaysWhatIsWrong(string problem, object change)
		{
			var e = Assert.ThrowsExactly<InvalidDataException>(() => Load(((Func<SavedGame, SavedGame>)change)(SmallSave())));

			StringAssert.StartsWith(e.Message, "This saved game is not valid:");
			StringAssert.Contains(e.Message, problem);
		}
	}
}
