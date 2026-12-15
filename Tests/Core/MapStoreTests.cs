using System;
using System.IO;
using System.Linq;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.IO;
using TBS.Core.Maps;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class MapStoreTests
	{
		private const string BundledFolder = @"C:\Game\Content\Maps";
		private const string UserFolder = @"C:\Users\Me\AppData\Local\TBS\Maps";
		private IFileSystem _fileSystem;
		private ListLogger<MapStore> _log;
		private MapStore _store;

		[TestInitialize]
		public void SetUp()
		{
			_fileSystem = A.Fake<IFileSystem>();
			_log = new ListLogger<MapStore>();
			_store = new MapStore(_fileSystem, BundledFolder, UserFolder, _log);
		}

		private void GivenFiles(string folder, params string[] mapNames)
		{
			A.CallTo(() => _fileSystem.DirectoryExists(folder)).Returns(true);
			A.CallTo(() => _fileSystem.GetFiles(folder, "*.txt")).Returns(mapNames.Select(n => Path.Combine(folder, n + ".txt")).ToArray());
			foreach (var name in mapNames)
				A.CallTo(() => _fileSystem.FileExists(Path.Combine(folder, name + ".txt"))).Returns(true);
		}

		private static void NothingWrittenIn(IFileSystem fileSystem, string folder)
		{
			A.CallTo(() => fileSystem.WriteAllText(A<string>.That.StartsWith(folder), A<string>._)).MustNotHaveHappened();
			A.CallTo(() => fileSystem.MoveFile(A<string>._, A<string>.That.StartsWith(folder), A<bool>._)).MustNotHaveHappened();
			A.CallTo(() => fileSystem.DeleteFile(A<string>.That.StartsWith(folder))).MustNotHaveHappened();
			A.CallTo(() => fileSystem.CreateDirectory(folder)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Save_ChecksTheMap_WritesATemporaryFile_ThenReplacesTheOldOne()
		{
			var lines = MapDocumentTests.TwoPlayerDocument().ToLines();
			var path = Path.Combine(UserFolder, "My map.txt");

			_store.Save("My map", lines, GameData.CreateTerrains(), TestData.Catalog());

			A.CallTo(() => _fileSystem.CreateDirectory(UserFolder)).MustHaveHappenedOnceExactly()
				.Then(A.CallTo(() => _fileSystem.WriteAllText(path + ".tmp", string.Join("\r\n", lines) + "\r\n")).MustHaveHappenedOnceExactly())
				.Then(A.CallTo(() => _fileSystem.MoveFile(path + ".tmp", path, true)).MustHaveHappenedOnceExactly());
		}

		[TestMethod]
		public void Save_ABundledMap_WritesACopyInTheUserFolder_AndLeavesTheBundledFile()
		{
			GivenFiles(BundledFolder, "Island");
			var userPath = Path.Combine(UserFolder, "Island.txt");

			_store.Save("Island", MapTests.TwoPlayerMap(), GameData.CreateTerrains(), TestData.Catalog());

			A.CallTo(() => _fileSystem.MoveFile(userPath + ".tmp", userPath, true)).MustHaveHappenedOnceExactly();
			NothingWrittenIn(_fileSystem, BundledFolder);
		}

		[TestMethod]
		public void Save_AnInvalidMap_WritesNothing()
		{
			var lines = MapTests.TwoPlayerMap();
			lines[11] = "0z10"; // unknown terrain

			Assert.ThrowsExactly<InvalidDataException>(() => _store.Save("My map", lines, GameData.CreateTerrains(), TestData.Catalog()));

			A.CallTo(() => _fileSystem.WriteAllText(A<string>._, A<string>._)).MustNotHaveHappened();
			A.CallTo(() => _fileSystem.MoveFile(A<string>._, A<string>._, A<bool>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Save_DiskError_RemovesTheTemporaryFile_AndLeavesTheOldOne()
		{
			var path = Path.Combine(UserFolder, "My map.txt");
			A.CallTo(() => _fileSystem.MoveFile(A<string>._, A<string>._, A<bool>._)).Throws(new IOException("Disk full."));

			var e = Assert.ThrowsExactly<IOException>(() => _store.Save("My map", MapTests.TwoPlayerMap(), GameData.CreateTerrains(), TestData.Catalog()));

			Assert.AreEqual("Disk full.", e.Message);
			A.CallTo(() => _fileSystem.DeleteFile(path + ".tmp")).MustHaveHappenedOnceExactly();
			A.CallTo(() => _fileSystem.DeleteFile(path)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Save_CleanupErrors_DontHideTheRealError()
		{
			A.CallTo(() => _fileSystem.WriteAllText(A<string>._, A<string>._)).Throws(new UnauthorizedAccessException("Access denied."));
			A.CallTo(() => _fileSystem.DeleteFile(A<string>._)).Throws(new IOException());

			Assert.ThrowsExactly<UnauthorizedAccessException>(() => _store.Save("My map", MapTests.TwoPlayerMap(), GameData.CreateTerrains(), TestData.Catalog()));
			var warning = _log.SingleWarning();
			Assert.IsInstanceOfType<IOException>(warning.Exception);
			StringAssert.Contains(warning.Message, Path.Combine(UserFolder, "My map.txt.tmp"));
		}

		[TestMethod]
		public void PathFor_AMapOnlyBundled_IsTheBundledFile()
		{
			GivenFiles(BundledFolder, "Island");

			Assert.AreEqual(Path.Combine(BundledFolder, "Island.txt"), _store.PathFor("Island"));
		}

		[TestMethod]
		public void PathFor_AUserMap_IsTheUserFile_EvenWhenABundledMapHasTheSameName()
		{
			GivenFiles(BundledFolder, "Island");
			GivenFiles(UserFolder, "Island");

			Assert.AreEqual(Path.Combine(UserFolder, "Island.txt"), _store.PathFor("Island"));
		}

		[TestMethod]
		public void UserPathFor_IsTheNameWithTheTxtExtensionInTheUserFolder()
		{
			Assert.AreEqual(Path.Combine(UserFolder, "My map.txt"), _store.UserPathFor("My map"));
		}

		[TestMethod]
		public void GetMapNames_ListsTxtFilesSortedWithoutExtensions()
		{
			GivenFiles(BundledFolder, "b", "A", "c");

			CollectionAssert.AreEqual(new[] { "A", "b", "c" }, _store.GetMapNames());
		}

		[TestMethod]
		public void GetMapNames_ListsBothFolders_EachNameOnce_WithTheUserSpelling()
		{
			GivenFiles(BundledFolder, "Island", "Desert");
			GivenFiles(UserFolder, "My map", "ISLAND");

			CollectionAssert.AreEqual(new[] { "Desert", "ISLAND", "My map" }, _store.GetMapNames());
		}

		[TestMethod]
		public void GetMapNames_WithoutTheFolders_IsEmpty()
		{
			Assert.AreEqual(0, _store.GetMapNames().Length);
			A.CallTo(() => _fileSystem.GetFiles(A<string>._, A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void GetMapNames_WithOnlyTheBundledFolder_ListsTheBundledMaps()
		{
			GivenFiles(BundledFolder, "Island");

			CollectionAssert.AreEqual(new[] { "Island" }, _store.GetMapNames());
			A.CallTo(() => _fileSystem.GetFiles(UserFolder, A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Exists_IsTrueForAMapInEitherFolder()
		{
			GivenFiles(BundledFolder, "Bundled");
			GivenFiles(UserFolder, "Mine");

			Assert.IsTrue(_store.Exists("Bundled"));
			Assert.IsTrue(_store.Exists("Mine"));
			Assert.IsFalse(_store.Exists("missing"));
		}

		[TestMethod]
		public void IsUserMap_AndIsBundledMap_SayWhichFolderHasTheMap()
		{
			GivenFiles(BundledFolder, "Bundled", "Copied");
			GivenFiles(UserFolder, "Mine", "Copied");

			Assert.IsFalse(_store.IsUserMap("Bundled"));
			Assert.IsTrue(_store.IsBundledMap("Bundled"));
			Assert.IsTrue(_store.IsUserMap("Mine"));
			Assert.IsFalse(_store.IsBundledMap("Mine"));
			Assert.IsTrue(_store.IsUserMap("Copied"));
			Assert.IsTrue(_store.IsBundledMap("Copied"));
		}

		[TestMethod]
		public void Load_ParsesTheFile()
		{
			A.CallTo(() => _fileSystem.ReadLines(_store.PathFor("test"))).Returns(MapTests.TwoPlayerMap());

			var map = _store.Load("test", GameData.CreateTerrains(), TestData.Catalog(), (i, v) => new Player(i + 1, v));

			Assert.AreEqual("Test map", map.Name);
		}

		[TestMethod]
		public void Load_PrefersTheUsersCopyOfABundledMap()
		{
			GivenFiles(BundledFolder, "test");
			GivenFiles(UserFolder, "test");
			A.CallTo(() => _fileSystem.ReadLines(Path.Combine(UserFolder, "test.txt"))).Returns(MapTests.TwoPlayerMap());

			var map = _store.Load("test", GameData.CreateTerrains(), TestData.Catalog(), (i, v) => new Player(i + 1, v));

			Assert.AreEqual("Test map", map.Name);
			A.CallTo(() => _fileSystem.ReadLines(Path.Combine(BundledFolder, "test.txt"))).MustNotHaveHappened();
		}

		[TestMethod]
		public void Load_PassesOnReadErrors()
		{
			A.CallTo(() => _fileSystem.ReadLines(A<string>._)).Throws(new FileNotFoundException("gone"));

			Assert.ThrowsExactly<FileNotFoundException>(() =>
				_store.Load("test", GameData.CreateTerrains(), TestData.Catalog(), (i, v) => new Player(i + 1, v)));
		}

		[TestMethod]
		public void Create_WritesANewMapInTheUserFolder()
		{
			string written = null;
			var path = Path.Combine(UserFolder, "New.txt");
			A.CallTo(() => _fileSystem.WriteAllText(path, A<string>._))
				.Invokes((string p, string contents) => written = contents);

			_store.Create("New", 5, 4);

			A.CallTo(() => _fileSystem.CreateDirectory(UserFolder)).MustHaveHappenedOnceExactly()
				.Then(A.CallTo(() => _fileSystem.WriteAllText(path, A<string>._)).MustHaveHappenedOnceExactly());
			Assert.AreEqual(MapStore.NewMapText("New", 5, 4), written);
			NothingWrittenIn(_fileSystem, BundledFolder);
		}

		[TestMethod]
		public void Save_Renamed_WritesTheNewFile_ThenDeletesTheOldOne()
		{
			GivenFiles(UserFolder, "Old");
			var newPath = Path.Combine(UserFolder, "New.txt");

			Assert.IsTrue(_store.Save("New", MapTests.TwoPlayerMap(), GameData.CreateTerrains(), TestData.Catalog(), "Old"));

			A.CallTo(() => _fileSystem.MoveFile(newPath + ".tmp", newPath, true)).MustHaveHappenedOnceExactly()
				.Then(A.CallTo(() => _fileSystem.DeleteFile(Path.Combine(UserFolder, "Old.txt"))).MustHaveHappenedOnceExactly());
		}

		[TestMethod]
		public void Save_ARenamedBundledMap_WritesTheNewFile_AndLeavesTheBundledMap()
		{
			GivenFiles(BundledFolder, "Island");

			Assert.IsTrue(_store.Save("My island", MapTests.TwoPlayerMap(), GameData.CreateTerrains(), TestData.Catalog(), "Island"));

			var newPath = Path.Combine(UserFolder, "My island.txt");
			A.CallTo(() => _fileSystem.MoveFile(newPath + ".tmp", newPath, true)).MustHaveHappenedOnceExactly();
			A.CallTo(() => _fileSystem.DeleteFile(A<string>._)).MustNotHaveHappened();
			NothingWrittenIn(_fileSystem, BundledFolder);
		}

		[TestMethod]
		public void Save_RenamedToTheNameOfAnotherMap_IsRefused_AndWritesNothing()
		{
			GivenFiles(UserFolder, "Old");
			GivenFiles(BundledFolder, "Island");

			var e = Assert.ThrowsExactly<IOException>(() => _store.Save("Island", MapTests.TwoPlayerMap(), GameData.CreateTerrains(), TestData.Catalog(), "Old"));

			Assert.AreEqual("A map named \"Island\" already exists.", e.Message);
			A.CallTo(() => _fileSystem.WriteAllText(A<string>._, A<string>._)).MustNotHaveHappened();
			A.CallTo(() => _fileSystem.MoveFile(A<string>._, A<string>._, A<bool>._)).MustNotHaveHappened();
			A.CallTo(() => _fileSystem.DeleteFile(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Save_RenamedOnlyInCase_WritesTheFile_AndDeletesNothing()
		{
			GivenFiles(UserFolder, "island");
			var newPath = Path.Combine(UserFolder, "Island.txt");

			Assert.IsTrue(_store.Save("Island", MapTests.TwoPlayerMap(), GameData.CreateTerrains(), TestData.Catalog(), "island"));

			A.CallTo(() => _fileSystem.MoveFile(newPath + ".tmp", newPath, true)).MustHaveHappenedOnceExactly();
			A.CallTo(() => _fileSystem.DeleteFile(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Save_Renamed_WhenWritingFails_KeepsTheOldFile()
		{
			GivenFiles(UserFolder, "Old");
			A.CallTo(() => _fileSystem.MoveFile(A<string>._, A<string>._, A<bool>._)).Throws(new IOException("Disk full."));

			Assert.ThrowsExactly<IOException>(() => _store.Save("New", MapTests.TwoPlayerMap(), GameData.CreateTerrains(), TestData.Catalog(), "Old"));

			A.CallTo(() => _fileSystem.DeleteFile(Path.Combine(UserFolder, "Old.txt"))).MustNotHaveHappened();
		}

		[TestMethod]
		public void Save_Renamed_WhenTheOldFileCantBeDeleted_StillSaves_AndSaysSo()
		{
			GivenFiles(UserFolder, "Old");
			A.CallTo(() => _fileSystem.DeleteFile(Path.Combine(UserFolder, "Old.txt"))).Throws(new UnauthorizedAccessException("Access denied."));
			var newPath = Path.Combine(UserFolder, "New.txt");

			Assert.IsFalse(_store.Save("New", MapTests.TwoPlayerMap(), GameData.CreateTerrains(), TestData.Catalog(), "Old"));

			A.CallTo(() => _fileSystem.MoveFile(newPath + ".tmp", newPath, true)).MustHaveHappenedOnceExactly();
			var warning = _log.SingleWarning();
			Assert.IsInstanceOfType<UnauthorizedAccessException>(warning.Exception);
			StringAssert.Contains(warning.Message, "Old");
			StringAssert.Contains(warning.Message, "New");
		}

		[TestMethod]
		public void IsTakenByAnotherMap_IgnoresCase_AndTheMapItself()
		{
			GivenFiles(UserFolder, "Old");
			GivenFiles(BundledFolder, "Island");

			Assert.IsTrue(_store.IsTakenByAnotherMap("Island", "Old"));
			Assert.IsTrue(_store.IsTakenByAnotherMap("Old", "Island"));
			Assert.IsFalse(_store.IsTakenByAnotherMap("New", "Old"));
			Assert.IsFalse(_store.IsTakenByAnotherMap("OLD", "Old"), "the map itself, in another case");
			Assert.IsFalse(_store.IsTakenByAnotherMap("Old", "Old"));
		}

		[TestMethod]
		public void Delete_DeletesTheUsersMapFile()
		{
			GivenFiles(UserFolder, "Old");

			_store.Delete("Old");

			A.CallTo(() => _fileSystem.DeleteFile(Path.Combine(UserFolder, "Old.txt"))).MustHaveHappenedOnceExactly();
		}

		[TestMethod]
		public void Delete_TheUsersCopyOfABundledMap_LeavesTheBundledMap()
		{
			GivenFiles(BundledFolder, "Island");
			GivenFiles(UserFolder, "Island");

			_store.Delete("Island");

			A.CallTo(() => _fileSystem.DeleteFile(Path.Combine(UserFolder, "Island.txt"))).MustHaveHappenedOnceExactly();
			NothingWrittenIn(_fileSystem, BundledFolder);
		}

		[TestMethod]
		public void Delete_ABundledMap_IsRefused()
		{
			GivenFiles(BundledFolder, "Island");

			Assert.ThrowsExactly<InvalidOperationException>(() => _store.Delete("Island"));

			A.CallTo(() => _fileSystem.DeleteFile(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void NewMapText_IsAValidMapOfPlainsForTwoPlayers()
		{
			var text = MapStore.NewMapText("Fresh", 6, 3);

			var map = Map.Parse("Fresh", text.Split('\n'), GameData.CreateTerrains(), TestData.Catalog(), (i, v) => new Player(i + 1, v));

			Assert.AreEqual("Fresh", map.Name);
			Assert.AreEqual(6, map.Width);
			Assert.AreEqual(3, map.Height);
			Assert.AreEqual(2, map.Players.Length);
			Assert.IsTrue(map.Terrains.Cast<Terrain>().All(t => t.Type == "Plains"));
			Assert.AreEqual(0, map.Units.Count);
		}
	}
}
