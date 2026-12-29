using System;
using System.IO;
using System.Linq;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.IO;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Saves;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core.Saves
{
	[TestClass]
	public class AutosaveTests
	{
		private const string Folder = @"C:\Users\Me\AppData\Local\TBS\Saves";
		private static readonly Terrain[] TerrainTypes = GameData.CreateTerrains();
		private static readonly string AutosavePath = Path.Combine(Folder, Autosave.Name + ".json");
		private IFileSystem _fileSystem;
		private ListLogger<Autosave> _log;
		private SaveStore _store;
		private Unit _blueUnit;

		[TestInitialize]
		public void SetUp()
		{
			_fileSystem = A.Fake<IFileSystem>();
			_log = new ListLogger<Autosave>();
			_store = new SaveStore(_fileSystem, Folder);
		}

		/// <summary>A person against the computer, or against another person.</summary>
		private GameSession Game(bool blueIsAI = true)
		{
			var red = new Player(1, 1, 0);
			var blue = blueIsAI ? new PlayerAI(2, 2) : new Player(2, 2, 0);
			var board = new Board(9, 9, red, blue);
			board.AddUnit("Infantry", red, 0, 0);
			_blueUnit = board.AddUnit("Infantry", blue, 8, 8);
			return board.Session();
		}

		private Autosave AutosaveOf(GameSession session, bool loadedFromAutosave = false) =>
			new Autosave(_store, session, TerrainTypes, loadedFromAutosave, _log);

		private static void EndTurn(GameSession session) =>
			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);

		private int Saves() =>
			Fake.GetCalls(_fileSystem).Count(c => c.Method.Name == nameof(IFileSystem.MoveFile) && (string)c.Arguments[1] == AutosavePath);

		private void Defeat(GameSession session)
		{
			_blueUnit.Die();
			session.Units.Remove(_blueUnit);
			Assert.IsTrue(session.CheckForGameOver());
		}

		[TestMethod]
		[DataRow("Autosave", true)]
		[DataRow("AUTOSAVE", true)]
		[DataRow("Autosave 2", false)]
		[DataRow("My game", false)]
		public void IsReservedName_IsTheAutosavesName_InCapitalsOrNot(string name, bool reserved)
		{
			Assert.AreEqual(reserved, Autosave.IsReservedName(name));
		}

		[TestMethod]
		public void ANewOrLoadedGame_IsNotSavedBeforeTheNextTurn()
		{
			var autosave = AutosaveOf(Game());

			Assert.IsNull(autosave.Update());

			Assert.AreEqual(0, Saves());
		}

		[TestMethod]
		public void APersonsTurn_IsSavedOnceWhenItStarts()
		{
			var session = Game();
			var autosave = AutosaveOf(session);
			EndTurn(session);
			session.FinishAITurns();

			autosave.Update();
			autosave.Update();

			Assert.AreEqual(1, Saves());
			Assert.AreEqual(2, session.Turn);
		}

		[TestMethod]
		public void TheSave_IsANormalSavedGame_ThatLoadsAsTheGame()
		{
			var session = Game();
			var autosave = AutosaveOf(session);
			string written = null;
			A.CallTo(() => _fileSystem.WriteAllText(AutosavePath + ".tmp", A<string>._)).Invokes((string _, string text) => written = text);
			EndTurn(session);
			session.FinishAITurns();

			autosave.Update();
			A.CallTo(() => _fileSystem.ReadLines(AutosavePath)).Returns(written.Split('\n'));
			var loaded = _store.Load(Autosave.Name, TerrainTypes, TestData.Catalog(), DecisionFactory.CreateDefault());

			Assert.AreEqual(GameDescription.Of(session), GameDescription.Of(loaded));
		}

		[TestMethod]
		public void TheAIsTurn_IsNotSaved()
		{
			var session = Game();
			var autosave = AutosaveOf(session);
			EndTurn(session);
			Assert.IsTrue(session.IsAITurn);

			autosave.Update();
			session.PlayAIStep();
			autosave.Update();

			Assert.AreEqual(0, Saves());
		}

		[TestMethod]
		public void EachPersonsTurn_IsSaved_WhenPeoplePlayOneAnother()
		{
			var session = Game(blueIsAI: false);
			var autosave = AutosaveOf(session);

			EndTurn(session);
			autosave.Update();
			EndTurn(session);
			autosave.Update();

			Assert.AreEqual(2, Saves());
		}

		[TestMethod]
		public void AtTheEnd_TheAutosaveThisGameWrote_IsDeletedOnce()
		{
			var session = Game();
			var autosave = AutosaveOf(session);
			EndTurn(session);
			session.FinishAITurns();
			autosave.Update();
			A.CallTo(() => _fileSystem.FileExists(AutosavePath)).Returns(true);

			Defeat(session);
			autosave.Update();
			autosave.Update();

			A.CallTo(() => _fileSystem.DeleteFile(AutosavePath)).MustHaveHappenedOnceExactly();
			Assert.AreEqual(1, Saves(), "a finished game isn't saved");
		}

		[TestMethod]
		public void AtTheEnd_TheAutosaveTheGameWasLoadedFrom_IsDeleted()
		{
			var session = Game();
			var autosave = AutosaveOf(session, loadedFromAutosave: true);
			A.CallTo(() => _fileSystem.FileExists(AutosavePath)).Returns(true);

			Defeat(session);
			autosave.Update();

			A.CallTo(() => _fileSystem.DeleteFile(AutosavePath)).MustHaveHappenedOnceExactly();
		}

		[TestMethod]
		public void AtTheEnd_AnotherGamesAutosave_IsLeftAlone()
		{
			var session = Game();
			var autosave = AutosaveOf(session);
			A.CallTo(() => _fileSystem.FileExists(AutosavePath)).Returns(true);

			Defeat(session);
			autosave.Update();

			A.CallTo(() => _fileSystem.DeleteFile(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void AtTheEnd_NoAutosaveOnDisk_NothingIsDeleted()
		{
			var session = Game();
			var autosave = AutosaveOf(session, loadedFromAutosave: true);

			Defeat(session);
			autosave.Update();

			A.CallTo(() => _fileSystem.DeleteFile(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void AtTheEnd_ADeleteError_IsLogged()
		{
			var session = Game();
			var autosave = AutosaveOf(session, loadedFromAutosave: true);
			A.CallTo(() => _fileSystem.FileExists(AutosavePath)).Returns(true);
			var error = new UnauthorizedAccessException("Read-only.");
			A.CallTo(() => _fileSystem.DeleteFile(AutosavePath)).Throws(error);

			Defeat(session);

			Assert.IsNull(autosave.Update());
			Assert.AreSame(error, _log.SingleWarning().Exception);
		}

		[TestMethod]
		public void AWriteError_IsReportedOncePerGame_AndLoggedEachTime()
		{
			var session = Game(blueIsAI: false);
			var autosave = AutosaveOf(session);
			A.CallTo(() => _fileSystem.MoveFile(A<string>._, AutosavePath, true)).Throws(new IOException("Disk full."));

			EndTurn(session);
			var first = autosave.Update();
			EndTurn(session);
			var second = autosave.Update();

			Assert.AreEqual(string.Format(Strings.Autosave_Failed, "Disk full."), first);
			Assert.IsNull(second, "play is never interrupted twice");
			Assert.AreEqual(2, _log.Warnings.Count());
		}

		[TestMethod]
		public void AFailedWrite_DoesNotMakeTheAutosaveThisGames()
		{
			var session = Game();
			var autosave = AutosaveOf(session);
			A.CallTo(() => _fileSystem.WriteAllText(A<string>._, A<string>._)).Throws(new UnauthorizedAccessException("Denied."));
			A.CallTo(() => _fileSystem.FileExists(AutosavePath)).Returns(true);
			EndTurn(session);
			session.FinishAITurns();
			Assert.IsNotNull(autosave.Update());

			Defeat(session);
			autosave.Update();

			A.CallTo(() => _fileSystem.DeleteFile(AutosavePath)).MustNotHaveHappened();
		}
	}
}
