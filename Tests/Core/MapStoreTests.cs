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
		private const string Folder = @"C:\Game\Content\Maps";
		private IFileSystem _fileSystem;
		private MapStore _store;

		[TestInitialize]
		public void SetUp()
		{
			_fileSystem = A.Fake<IFileSystem>();
			_store = new MapStore(_fileSystem, Folder);
		}

		[TestMethod]
		public void Save_ChecksTheMap_WritesATemporaryFile_ThenReplacesTheOldOne()
		{
			var lines = MapDocumentTests.TwoPlayerDocument().ToLines();
			var path = Path.Combine(Folder, "My map.txt");

			_store.Save("My map", lines, GameData.CreateTerrains());

			A.CallTo(() => _fileSystem.CreateDirectory(Folder)).MustHaveHappenedOnceExactly()
				.Then(A.CallTo(() => _fileSystem.WriteAllText(path + ".tmp", string.Join("\r\n", lines) + "\r\n")).MustHaveHappenedOnceExactly())
				.Then(A.CallTo(() => _fileSystem.MoveFile(path + ".tmp", path, true)).MustHaveHappenedOnceExactly());
		}

		[TestMethod]
		public void Save_AnInvalidMap_WritesNothing()
		{
			var lines = MapTests.TwoPlayerMap();
			lines[11] = "0z10"; // unknown terrain

			Assert.ThrowsExactly<InvalidDataException>(() => _store.Save("My map", lines, GameData.CreateTerrains()));

			A.CallTo(() => _fileSystem.WriteAllText(A<string>._, A<string>._)).MustNotHaveHappened();
			A.CallTo(() => _fileSystem.MoveFile(A<string>._, A<string>._, A<bool>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Save_DiskError_RemovesTheTemporaryFile_AndLeavesTheOldOne()
		{
			var path = Path.Combine(Folder, "My map.txt");
			A.CallTo(() => _fileSystem.MoveFile(A<string>._, A<string>._, A<bool>._)).Throws(new IOException("Disk full."));

			var e = Assert.ThrowsExactly<IOException>(() => _store.Save("My map", MapTests.TwoPlayerMap(), GameData.CreateTerrains()));

			Assert.AreEqual("Disk full.", e.Message);
			A.CallTo(() => _fileSystem.DeleteFile(path + ".tmp")).MustHaveHappenedOnceExactly();
			A.CallTo(() => _fileSystem.DeleteFile(path)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Save_CleanupErrors_DontHideTheRealError()
		{
			A.CallTo(() => _fileSystem.WriteAllText(A<string>._, A<string>._)).Throws(new UnauthorizedAccessException("Access denied."));
			A.CallTo(() => _fileSystem.DeleteFile(A<string>._)).Throws(new IOException());

			Assert.ThrowsExactly<UnauthorizedAccessException>(() => _store.Save("My map", MapTests.TwoPlayerMap(), GameData.CreateTerrains()));
		}

		[TestMethod]
		public void PathFor_IsTheNameWithTheTxtExtensionInTheFolder()
		{
			Assert.AreEqual(Path.Combine(Folder, "My map.txt"), _store.PathFor("My map"));
		}

		[TestMethod]
		public void GetMapNames_ListsTxtFilesSortedWithoutExtensions()
		{
			A.CallTo(() => _fileSystem.DirectoryExists(Folder)).Returns(true);
			A.CallTo(() => _fileSystem.GetFiles(Folder, "*.txt")).Returns(new[]
			{
				Path.Combine(Folder, "b.txt"),
				Path.Combine(Folder, "A.txt"),
				Path.Combine(Folder, "c.txt"),
			});

			CollectionAssert.AreEqual(new[] { "A", "b", "c" }, _store.GetMapNames());
		}

		[TestMethod]
		public void GetMapNames_WithoutTheFolder_IsEmpty()
		{
			A.CallTo(() => _fileSystem.DirectoryExists(Folder)).Returns(false);

			Assert.AreEqual(0, _store.GetMapNames().Length);
			A.CallTo(() => _fileSystem.GetFiles(A<string>._, A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Exists_ChecksTheMapFile()
		{
			A.CallTo(() => _fileSystem.FileExists(_store.PathFor("here"))).Returns(true);

			Assert.IsTrue(_store.Exists("here"));
			Assert.IsFalse(_store.Exists("missing"));
		}

		[TestMethod]
		public void Load_ParsesTheFile()
		{
			A.CallTo(() => _fileSystem.ReadLines(_store.PathFor("test"))).Returns(MapTests.TwoPlayerMap());

			var map = _store.Load("test", GameData.CreateTerrains(), (i, v) => new Player(i + 1, v));

			Assert.AreEqual("Test map", map.Name);
		}

		[TestMethod]
		public void Load_PassesOnReadErrors()
		{
			A.CallTo(() => _fileSystem.ReadLines(A<string>._)).Throws(new FileNotFoundException("gone"));

			Assert.ThrowsExactly<FileNotFoundException>(() =>
				_store.Load("test", GameData.CreateTerrains(), (i, v) => new Player(i + 1, v)));
		}

		[TestMethod]
		public void Create_WritesANewMapInTheFolder()
		{
			string written = null;
			A.CallTo(() => _fileSystem.WriteAllText(_store.PathFor("New"), A<string>._))
				.Invokes((string path, string contents) => written = contents);

			_store.Create("New", 5, 4);

			A.CallTo(() => _fileSystem.CreateDirectory(Folder)).MustHaveHappenedOnceExactly()
				.Then(A.CallTo(() => _fileSystem.WriteAllText(_store.PathFor("New"), A<string>._)).MustHaveHappenedOnceExactly());
			Assert.AreEqual(MapStore.NewMapText("New", 5, 4), written);
		}

		[TestMethod]
		public void Delete_DeletesTheMapFile()
		{
			_store.Delete("Old");

			A.CallTo(() => _fileSystem.DeleteFile(_store.PathFor("Old"))).MustHaveHappenedOnceExactly();
		}

		[TestMethod]
		public void NewMapText_IsAValidMapOfPlainsForTwoPlayers()
		{
			var text = MapStore.NewMapText("Fresh", 6, 3);

			var map = Map.Parse("Fresh", text.Split('\n'), GameData.CreateTerrains(), (i, v) => new Player(i + 1, v));

			Assert.AreEqual("Fresh", map.Name);
			Assert.AreEqual(6, map.Width);
			Assert.AreEqual(3, map.Height);
			Assert.AreEqual(2, map.Players.Length);
			Assert.IsTrue(map.Terrains.Cast<Terrain>().All(t => t.Type == "Plains"));
			Assert.AreEqual(0, map.Units.Count);
		}
	}
}
