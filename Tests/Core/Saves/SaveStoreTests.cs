using System;
using System.IO;
using System.Linq;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;
using TBS.Core;
using TBS.Core.IO;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Saves;
using TBS.Core.Session;

namespace TBS.Tests.Core.Saves
{
	[TestClass]
	public class SaveStoreTests
	{
		private const string Folder = @"C:\Users\Me\AppData\Local\TBS\Saves";
		private static readonly Terrain[] TerrainTypes = GameData.CreateTerrains();
		private static readonly string SavePath = Path.Combine(Folder, "My game.json");
		private IFileSystem _fileSystem;
		private ListLogger<SaveStore> _log;
		private SaveStore _store;

		[TestInitialize]
		public void SetUp()
		{
			_fileSystem = A.Fake<IFileSystem>();
			_log = new ListLogger<SaveStore>();
			_store = new SaveStore(_fileSystem, Folder, _log);
		}

		private static GameSession Game()
		{
			var red = new Player(1, 1, 5000);
			var board = new Board(5, 5, red, new PlayerAI(2, 2));
			board.AddUnit("Infantry", red, 2, 3);
			return board.Session();
		}

		[TestMethod]
		public void SavingThenLoading_GivesTheSameGame()
		{
			var session = Game();
			string written = null;
			A.CallTo(() => _fileSystem.WriteAllText(A<string>._, A<string>._)).Invokes((string _, string text) => written = text);

			_store.Save("My game", session, TerrainTypes);
			A.CallTo(() => _fileSystem.ReadLines(SavePath)).Returns(written.Split('\n'));
			var loaded = _store.Load("My game", TerrainTypes, TestData.Catalog(), DecisionFactory.CreateDefault());

			Assert.AreEqual(GameDescription.Of(session), GameDescription.Of(loaded));
		}

		[TestMethod]
		public void Save_WritesATemporaryFile_ThenReplacesTheOldOne()
		{
			_store.Save("My game", Game(), TerrainTypes);

			A.CallTo(() => _fileSystem.CreateDirectory(Folder)).MustHaveHappenedOnceExactly()
				.Then(A.CallTo(() => _fileSystem.WriteAllText(SavePath + ".tmp", A<string>._)).MustHaveHappenedOnceExactly())
				.Then(A.CallTo(() => _fileSystem.MoveFile(SavePath + ".tmp", SavePath, true)).MustHaveHappenedOnceExactly());
		}

		[TestMethod]
		public void Save_DiskError_RemovesTheTemporaryFile_AndLeavesTheOldOne()
		{
			A.CallTo(() => _fileSystem.MoveFile(A<string>._, A<string>._, A<bool>._)).Throws(new IOException("Disk full."));

			Assert.ThrowsExactly<IOException>(() => _store.Save("My game", Game(), TerrainTypes));

			A.CallTo(() => _fileSystem.DeleteFile(SavePath + ".tmp")).MustHaveHappenedOnceExactly();
			A.CallTo(() => _fileSystem.DeleteFile(SavePath)).MustNotHaveHappened();
		}

		[TestMethod]
		[DataRow("")]
		[DataRow("..\\Maps\\Island")]
		[DataRow("NUL")]
		public void Save_ANameThatCantBeAFile_WritesNothing(string name)
		{
			Assert.ThrowsExactly<ArgumentException>(() => _store.Save(name, Game(), TerrainTypes));

			A.CallTo(() => _fileSystem.WriteAllText(A<string>._, A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Load_AnotherFile_IsRefused()
		{
			A.CallTo(() => _fileSystem.ReadLines(SavePath)).Returns(new[] { "Island", "5", "5" });

			Assert.ThrowsExactly<InvalidDataException>(() =>
				_store.Load("My game", TerrainTypes, TestData.Catalog(), DecisionFactory.CreateDefault()));
		}

		[TestMethod]
		public void GetNames_ListsTheSavedGames_LatestFirst()
		{
			var paths = new[] { "Day 4", "Day 5", "Day 3" }.Select(n => Path.Combine(Folder, n + ".json")).ToArray();
			A.CallTo(() => _fileSystem.DirectoryExists(Folder)).Returns(true);
			A.CallTo(() => _fileSystem.GetFiles(Folder, "*.json")).Returns(paths);
			A.CallTo(() => _fileSystem.GetLastWriteTimeUtc(paths[0])).Returns(new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc));
			A.CallTo(() => _fileSystem.GetLastWriteTimeUtc(paths[1])).Returns(new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc));
			A.CallTo(() => _fileSystem.GetLastWriteTimeUtc(paths[2])).Returns(new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc));

			CollectionAssert.AreEqual(new[] { "Day 5", "Day 4", "Day 3" }, _store.GetNames());
		}

		[TestMethod]
		public void GetNames_NothingSavedYet_IsEmpty()
		{
			A.CallTo(() => _fileSystem.DirectoryExists(Folder)).Returns(false);

			Assert.AreEqual(0, _store.GetNames().Length);
		}

		private static GameSession GameOn(string mapName)
		{
			var board = new Board(5, 5, new Player(1, 1), new Player(2, 2));
			return new GameSession(Map.FromParts(mapName, board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog));
		}

		[TestMethod]
		public void SuggestName_IsTheMapAndTheDay_InThePlayersLanguage()
		{
			var session = GameOn("1W1 - Spann Island");
			Assert.AreEqual("1W1 - Spann Island - day 1", SaveStore.SuggestName(session));

			try
			{
				Languages.Apply("fr");
				Assert.AreEqual("1W1 - Spann Island - jour 1", SaveStore.SuggestName(session));
			}
			finally
			{
				TestData.UseEnglish();
			}
		}

		[TestMethod]
		public void SuggestName_CutsALongMapName_SoTheNameCanBeUsed()
		{
			var name = SaveStore.SuggestName(GameOn(new string('a', GamePaths.MaxMapNameLength)));

			Assert.AreEqual(GamePaths.MaxMapNameLength, name.Length);
			StringAssert.EndsWith(name, "a - day 1");
			Assert.IsTrue(GamePaths.IsValidMapName(name));
		}

		[TestMethod]
		public void Exists_AsksTheDisk()
		{
			A.CallTo(() => _fileSystem.FileExists(SavePath)).Returns(true);

			Assert.IsTrue(_store.Exists("My game"));
			Assert.IsFalse(_store.Exists("Another"));
		}

		[TestMethod]
		public void Delete_DeletesTheFile()
		{
			_store.Delete("My game");

			A.CallTo(() => _fileSystem.DeleteFile(SavePath)).MustHaveHappenedOnceExactly();
		}

		[TestMethod]
		public void DisplayName_OfAGameThePlayerNamed_IsItsName()
		{
			Assert.AreEqual("My game", _store.DisplayName("My game"));

			A.CallTo(() => _fileSystem.ReadLines(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void DisplayName_OfTheAutosave_IsItsMapAndDay()
		{
			var red = new Player(1, 1);
			var board = new Board(5, 5, red, new PlayerAI(2, 2));
			board.AddUnit("Infantry", red, 2, 3);
			var session = new GameSession(board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog) { MapName = "Island" };
			string written = null;
			A.CallTo(() => _fileSystem.WriteAllText(A<string>._, A<string>._)).Invokes((string _, string text) => written = text);
			_store.Save(Autosave.Name, session, TerrainTypes);
			A.CallTo(() => _fileSystem.ReadLines(Path.Combine(Folder, "Autosave.json"))).Returns(written.Split('\n'));

			Assert.AreEqual(string.Format(Strings.LoadGame_Autosave, "Island", 1), _store.DisplayName(Autosave.Name));
		}

		[TestMethod]
		public void DisplayName_OfAnAutosaveThatCantBeRead_IsItsName_AndLogsWhy()
		{
			var error = new IOException("Locked.");
			A.CallTo(() => _fileSystem.ReadLines(A<string>._)).Throws(error);

			Assert.AreEqual(Autosave.Name, _store.DisplayName(Autosave.Name));
			Assert.AreSame(error, _log.SingleWarning().Exception);
		}

		[TestMethod]
		public void DisplayName_OfAnAutosaveThatIsntASavedGame_IsItsName()
		{
			A.CallTo(() => _fileSystem.ReadLines(A<string>._)).Returns(new[] { "not json" });

			Assert.AreEqual(Autosave.Name, _store.DisplayName(Autosave.Name));
		}

		[TestMethod]
		public void TheGamesOwnStore_IsInTheUsersFolder()
		{
			StringAssert.EndsWith(new SaveStore().PathFor("My game"), Path.Combine("TBS", "Saves", "My game.json"));
		}
	}
}
