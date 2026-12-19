using System.IO;
using System.Linq;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.IO;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class ActiveSkinTests
	{
		private const string Folder = @"C:\TBS\Skins";

		private static readonly ArtPicture Plains = new ArtPicture("Terrains/Medium/Plains", "png", 24, 24, 1, 1, 0);
		private static readonly ArtPicture Background = new ArtPicture("Menu/Background", "jpg", 1680, 1050, 1, 1, 0);

		private readonly IFileSystem _files = A.Fake<IFileSystem>();
		private readonly ListLogger<ActiveSkin> _log = new ListLogger<ActiveSkin>();
		private readonly ActiveSkin _skin;

		public ActiveSkinTests()
		{
			A.CallTo(() => _files.DirectoryExists(Path.Combine(Folder, "Winter"))).Returns(true);
			A.CallTo(() => _files.DirectoryExists(Path.Combine(Folder, "Neon"))).Returns(true);
			_skin = new ActiveSkin(new SkinStore(_files, Folder, @"C:\Game\Content"), _log);
		}

		private void FileIs(string skin, string file, byte[] contents)
		{
			var path = Path.Combine(Folder, skin, file);
			A.CallTo(() => _files.FileExists(path)).Returns(true);
			A.CallTo(() => _files.OpenRead(path)).ReturnsLazily(() => new MemoryStream(contents));
		}

		[TestMethod]
		public void TheGameStarts_WithItsOwnArt()
		{
			Assert.AreEqual(SkinStore.Default, _skin.Name);
			Assert.IsNull(_skin.Files);
			Assert.IsNull(_skin.TakeProblemsMessage());
		}

		[TestMethod]
		public void ChoosingASkin_UsesItsFiles()
		{
			FileIs("Winter", @"Terrains\Medium\Plains.png", TestData.PngHeader(24, 24));

			Assert.IsTrue(_skin.Choose("Winter"));

			Assert.AreEqual("Winter", _skin.Name);
			Assert.IsNotNull(_skin.Files.Load(Plains));
			Assert.IsNull(_skin.TakeProblemsMessage());
			Assert.AreEqual(0, _log.Entries.Count);
		}

		[TestMethod]
		public void ChoosingTheSameSkin_ChangesNothing()
		{
			_skin.Choose("Winter");
			var files = _skin.Files;

			Assert.IsFalse(_skin.Choose("Winter"));
			Assert.AreSame(files, _skin.Files);
		}

		[TestMethod]
		[DataRow("")]
		[DataRow(null)]
		public void TheGamesOwnArt_CanBeChosenAgain(string name)
		{
			_skin.Choose("Winter");

			Assert.IsTrue(_skin.Choose(name));

			Assert.AreEqual(SkinStore.Default, _skin.Name);
			Assert.IsNull(_skin.Files);
			Assert.AreEqual(0, _log.Entries.Count);
		}

		[TestMethod]
		public void ASkinThatIsGone_IsTheGamesOwnArt_AndLogged()
		{
			_skin.Choose("Winter");

			Assert.IsTrue(_skin.Choose("Summer"));

			Assert.AreEqual(SkinStore.Default, _skin.Name);
			Assert.IsNull(_skin.Files);
			StringAssert.Contains(_log.SingleWarning().Message, "Summer");
		}

		[TestMethod]
		public void Problems_AreToldAndLogged_OncePerSkin()
		{
			FileIs("Winter", @"Terrains\Medium\Plains.png", TestData.PngHeader(48, 32));
			_skin.Choose("Winter");

			_skin.Files.Load(Plains);
			Assert.AreEqual("Some pictures of the skin \"Winter\" can't be used,\nso the originals are shown:\n\nTerrains/Medium/Plains.png: 48x32, not 24x24",
				_skin.TakeProblemsMessage().Replace("\r\n", "\n"));
			StringAssert.Contains(_log.SingleWarning().Message, "Terrains/Medium/Plains.png");
			StringAssert.Contains(_log.SingleWarning().Message, "Winter");

			_skin.Files.Load(Plains);
			Assert.IsNull(_skin.TakeProblemsMessage(), "the next screen has the same problem");

			_skin.Choose("Neon");
			_skin.Choose("Winter");
			_skin.Files.Load(Plains);
			Assert.IsNotNull(_skin.TakeProblemsMessage(), "the skin was chosen again");
		}

		[TestMethod]
		public void EveryKindOfProblem_IsExplained()
		{
			FileIs("Winter", @"Terrains\Medium\Plains.jpg", TestData.PngHeader(24, 24));
			FileIs("Winter", @"Menu\Background.jpg", new byte[SkinResolver.MaxFileSize + 1]);
			_skin.Choose("Winter");

			_skin.Files.Load(Plains);
			_skin.Files.Load(Background);
			_skin.Files.ReportUnreadable(Plains);

			var message = _skin.TakeProblemsMessage();
			StringAssert.Contains(message, "Terrains/Medium/Plains: must be a .png file");
			StringAssert.Contains(message, "Menu/Background.jpg: larger than 8 MB");
			StringAssert.Contains(message, "Terrains/Medium/Plains.png: can't be read");
		}

		[TestMethod]
		public void OnlyTheFirstProblems_AreListed_ButAllAreLogged()
		{
			_skin.Choose("Winter");
			for (var i = 1; i <= ActiveSkin.MaxProblemsShown + 2; ++i)
				_skin.Files.ReportUnreadable(Plains with { Path = "Picture" + i });

			var message = _skin.TakeProblemsMessage();

			StringAssert.Contains(message, "Picture" + ActiveSkin.MaxProblemsShown + ".png");
			Assert.IsFalse(message.Contains("Picture" + (ActiveSkin.MaxProblemsShown + 1)));
			StringAssert.EndsWith(message, "... and 2 more (see the log file)");
			Assert.AreEqual(ActiveSkin.MaxProblemsShown + 2, _log.Warnings.Count());
		}
	}
}
