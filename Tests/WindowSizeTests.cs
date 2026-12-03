using System.IO;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.IO;
using TBS.Settings;

namespace TBS.Tests
{
	[TestClass]
	public class WindowSizeTests
	{
		private const string Folder = @"C:\Game\Settings";
		private static readonly string SettingsFile = Path.Combine(Folder, "GeneralSettings.xml");

		private IFileSystem _fileSystem;
		private SettingsManager _settings;
		private MemoryStream _written;

		[TestInitialize]
		public void SetUp()
		{
			_fileSystem = A.Fake<IFileSystem>();
			_settings = new SettingsManager(_fileSystem, Folder);
			var stream = new MemoryStream();
			Serializer.Write(new GeneralSettings { Width = 800, Height = 480, Language = "fr" }, stream);
			var bytes = stream.ToArray();
			A.CallTo(() => _fileSystem.OpenRead(SettingsFile)).ReturnsLazily(() => new MemoryStream(bytes));
			A.CallTo(() => _fileSystem.Create(SettingsFile)).ReturnsLazily(() => _written = new MemoryStream());
		}

		[TestMethod]
		public void ANewWindowSize_IsSaved_KeepingTheOtherSettings()
		{
			Assert.IsTrue(WindowSize.Remember(_settings, false, 1024, 700));

			var saved = Serializer.Read<GeneralSettings>(new MemoryStream(_written.ToArray()));
			Assert.AreEqual(1024, saved.Width);
			Assert.AreEqual(700, saved.Height);
			Assert.AreEqual("fr", saved.Language);
		}

		[TestMethod]
		public void TheSameSize_IsNotSavedAgain()
		{
			Assert.IsFalse(WindowSize.Remember(_settings, false, 800, 480));
			A.CallTo(() => _fileSystem.Create(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void FullScreenAndMinimisedWindows_AreNotSaved()
		{
			Assert.IsFalse(WindowSize.Remember(_settings, true, 1920, 1080));
			Assert.IsFalse(WindowSize.Remember(_settings, false, 0, 0));
			Assert.IsFalse(WindowSize.Remember(_settings, false, 1024, 0));
			A.CallTo(() => _fileSystem.Create(A<string>._)).MustNotHaveHappened();
		}
	}
}
