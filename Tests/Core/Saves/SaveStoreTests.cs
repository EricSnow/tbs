using System;
using System.IO;
using System.Linq;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;
using TBS.Core.IO;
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
		public void GetNames_ListsTheSavedGames_Alphabetically()
		{
			A.CallTo(() => _fileSystem.DirectoryExists(Folder)).Returns(true);
			A.CallTo(() => _fileSystem.GetFiles(Folder, "*.json"))
				.Returns(new[] { "island", "Day 5", "My game" }.Select(n => Path.Combine(Folder, n + ".json")).ToArray());

			CollectionAssert.AreEqual(new[] { "Day 5", "island", "My game" }, _store.GetNames());
		}

		[TestMethod]
		public void GetNames_NothingSavedYet_IsEmpty()
		{
			A.CallTo(() => _fileSystem.DirectoryExists(Folder)).Returns(false);

			Assert.AreEqual(0, _store.GetNames().Length);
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
		public void TheGamesOwnStore_IsInTheUsersFolder()
		{
			StringAssert.EndsWith(new SaveStore().PathFor("My game"), Path.Combine("TBS", "Saves", "My game.json"));
		}
	}
}
