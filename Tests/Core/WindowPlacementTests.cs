using System.IO;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.IO;
using TBS.Core.Localization;
using TBS.Core.Settings;

namespace TBS.Tests.Core
{
	[TestClass]
	public class WindowPlacementTests
	{
		private const string Folder = @"C:\Settings";
		private static readonly string SettingsFile = Path.Combine(Folder, "settings.xml");
		private static readonly Rectangle MainDisplay = new Rectangle(0, 0, 1920, 1080);

		private IFileSystem _fileSystem;
		private SettingsManager _settings;
		private MemoryStream _written;

		[TestInitialize]
		public void SetUp()
		{
			_fileSystem = A.Fake<IFileSystem>();
			_settings = new SettingsManager(_fileSystem, Folder);
			var stream = new MemoryStream();
			Serializer.Write(new GeneralSettings { Width = 800, Height = 480, Language = "fr", HasWindowPosition = true, WindowX = 10, WindowY = 20, Version = 1 }, stream);
			var bytes = stream.ToArray();
			A.CallTo(() => _fileSystem.OpenRead(SettingsFile)).ReturnsLazily(() => new MemoryStream(bytes));
			A.CallTo(() => _fileSystem.Create(SettingsFile + ".tmp")).ReturnsLazily(() => _written = new MemoryStream());
		}

		private GeneralSettings Saved() => Serializer.Read<GeneralSettings>(new MemoryStream(_written.ToArray()));

		[TestMethod]
		public void ANewSize_IsSaved_KeepingTheOtherSettings()
		{
			Assert.IsTrue(WindowPlacement.Remember(_settings, false, 1024, 700, null));

			var saved = Saved();
			Assert.AreEqual(1024, saved.Width);
			Assert.AreEqual(700, saved.Height);
			Assert.AreEqual("fr", saved.Language);
			Assert.AreEqual(10, saved.WindowX, "no position given: the saved one is kept");
		}

		[TestMethod]
		public void ANewPosition_IsSaved()
		{
			Assert.IsTrue(WindowPlacement.Remember(_settings, false, 800, 480, new Point(300, 200)));

			var saved = Saved();
			Assert.IsTrue(saved.HasWindowPosition);
			Assert.AreEqual(300, saved.WindowX);
			Assert.AreEqual(200, saved.WindowY);
		}

		[TestMethod]
		public void TheFirstPosition_IsSaved()
		{
			var stream = new MemoryStream();
			Serializer.Write(new GeneralSettings { Version = 1 }, stream);
			var bytes = stream.ToArray();
			A.CallTo(() => _fileSystem.OpenRead(SettingsFile)).ReturnsLazily(() => new MemoryStream(bytes));

			Assert.IsTrue(WindowPlacement.Remember(_settings, false, 800, 480, new Point(0, 0)));
			Assert.IsTrue(Saved().HasWindowPosition);
		}

		[TestMethod]
		public void NothingChanged_NothingSaved()
		{
			Assert.IsFalse(WindowPlacement.Remember(_settings, false, 800, 480, new Point(10, 20)));
			Assert.IsFalse(WindowPlacement.Remember(_settings, false, 800, 480, null));
			A.CallTo(() => _fileSystem.Create(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void FullScreenAndMinimisedWindows_AreNotSaved()
		{
			Assert.IsFalse(WindowPlacement.Remember(_settings, true, 1920, 1080, new Point(0, 0)));
			Assert.IsFalse(WindowPlacement.Remember(_settings, false, 0, 0, new Point(-32000, -32000)));
			Assert.IsFalse(WindowPlacement.Remember(_settings, false, 1024, 0, null));
			A.CallTo(() => _fileSystem.Create(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void StartPosition_NoneSaved_LeavesItToWindows()
		{
			Assert.IsNull(WindowPlacement.StartPosition(new GeneralSettings(), new Point(800, 480), MainDisplay, p => true));
		}

		[TestMethod]
		public void StartPosition_FullScreen_LeavesItToWindows()
		{
			var settings = new GeneralSettings { Fullscreen = true, HasWindowPosition = true, WindowX = 10, WindowY = 10 };

			Assert.IsNull(WindowPlacement.StartPosition(settings, new Point(800, 480), MainDisplay, p => true));
		}

		[TestMethod]
		public void StartPosition_OnAMonitor_IsUsedAsIs()
		{
			// For example on a second monitor to the left of the main one.
			var settings = new GeneralSettings { HasWindowPosition = true, WindowX = -1500, WindowY = 100 };
			Point? checkedPoint = null;

			var position = WindowPlacement.StartPosition(settings, new Point(800, 480), MainDisplay, p => { checkedPoint = p; return true; });

			Assert.AreEqual(new Point(-1500, 100), position);
			Assert.AreEqual(new Point(-1400, 110), checkedPoint, "the title bar is checked");
		}

		[TestMethod]
		public void StartPosition_OffEveryMonitor_IsMovedOntoTheMainDisplay()
		{
			var settings = new GeneralSettings { HasWindowPosition = true, WindowX = -1500, WindowY = 2000 };

			var position = WindowPlacement.StartPosition(settings, new Point(800, 480), MainDisplay, p => false);

			Assert.AreEqual(new Point(0, 600), position);
		}

		[TestMethod]
		public void StartPosition_WindowBiggerThanTheDisplay_GoesToItsTopLeft()
		{
			var settings = new GeneralSettings { HasWindowPosition = true, WindowX = 5000, WindowY = 5000 };

			var position = WindowPlacement.StartPosition(settings, new Point(4000, 3000), MainDisplay, p => false);

			Assert.AreEqual(new Point(0, 0), position);
		}
	}
}
