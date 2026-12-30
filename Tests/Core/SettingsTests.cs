using System;
using System.IO;
using System.Linq;
using System.Text;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core;
using TBS.Core.IO;
using TBS.Core.Localization;
using TBS.Core.Settings;

namespace TBS.Tests.Core
{
	[TestClass]
	public class SettingsTests
	{
		private const string Folder = @"C:\Users\Player\AppData\Local\TBS";
		private const string LegacyFolder = @"C:\Game\Content\Settings";
		private static readonly string SettingsFile = Path.Combine(Folder, "settings.xml");
		private static readonly string TemporaryFile = SettingsFile + ".tmp";
		private static readonly string LegacyFile = Path.Combine(LegacyFolder, "GeneralSettings.xml");

		private IFileSystem _fileSystem;
		private ListLogger<SettingsManager> _log;
		private SettingsManager _manager;

		[TestInitialize]
		public void SetUp()
		{
			_fileSystem = A.Fake<IFileSystem>();
			A.CallTo(() => _fileSystem.OpenRead(A<string>._)).Throws(new FileNotFoundException());
			_log = new ListLogger<SettingsManager>();
			_manager = new SettingsManager(_fileSystem, Folder, LegacyFolder, _log);
		}

		private static byte[] Xml(GeneralSettings settings)
		{
			var stream = new MemoryStream();
			Serializer.Write(settings, stream);
			return stream.ToArray();
		}

		private void FileContains(string path, byte[] bytes)
		{
			A.CallTo(() => _fileSystem.FileExists(path)).Returns(true);
			A.CallTo(() => _fileSystem.OpenRead(path)).ReturnsLazily(() => new MemoryStream(bytes));
		}

		private void FileContains(string path, string text) => FileContains(path, Encoding.UTF8.GetBytes(text));

		private MemoryStream CaptureSave()
		{
			var written = new MemoryStream();
			A.CallTo(() => _fileSystem.Create(TemporaryFile)).Returns(written);
			return written;
		}

		private static GeneralSettings Read(MemoryStream written) =>
			Serializer.Read<GeneralSettings>(new MemoryStream(written.ToArray()));

		[TestMethod]
		public void GeneralSettings_Defaults()
		{
			var settings = new GeneralSettings();

			Assert.IsFalse(settings.Fullscreen);
			Assert.AreEqual(800, settings.Width);
			Assert.AreEqual(480, settings.Height);
			Assert.AreEqual("", settings.Language);
			Assert.IsFalse(settings.ShowFps, "the frame rate is hidden by default");
			Assert.IsFalse(settings.ShowDebugInfo, "debug information is hidden by default");
			Assert.IsFalse(settings.HasWindowPosition);
			Assert.AreEqual(AISpeed.Normal, settings.AISpeed, "the AI's turn is shown at normal speed by default");
			Assert.AreEqual("", settings.Skin, "the game's own art is used by default");
			Assert.AreEqual(0, settings.KeyBindings.Count, "every command uses its default key");
			Assert.AreEqual(4, settings.CurrentVersion);
		}

		[TestMethod]
		public void GeneralSettings_AreSavedAsSettingsXml()
		{
			Assert.AreEqual("settings", SettingsManager.FileNameFor(typeof(GeneralSettings)));
			Assert.AreEqual("String", SettingsManager.FileNameFor(typeof(string)), "types without the attribute use their name");
		}

		[TestMethod]
		public void TheSettingsFolder_IsPerUser()
		{
			Assert.IsTrue(GamePaths.SettingsDirectory.EndsWith(Path.DirectorySeparatorChar + "TBS"));
			Assert.IsTrue(GamePaths.SettingsDirectory.StartsWith(
				Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify)));
			Assert.AreEqual(Path.Combine(GamePaths.ContentDirectory, "Settings"), GamePaths.LegacySettingsDirectory);

			var manager = new SettingsManager();
			Assert.AreEqual(GamePaths.SettingsDirectory, manager.Directory);
			Assert.AreEqual(GamePaths.LegacySettingsDirectory, manager.LegacyDirectory);
		}

		[TestMethod]
		public void Serializer_RoundTrip()
		{
			var original = new GeneralSettings
			{
				Fullscreen = true, Width = 1920, Height = 1080, Language = "fr", ShowFps = true, ShowDebugInfo = true,
				HasWindowPosition = true, WindowX = -1200, WindowY = 40, AISpeed = AISpeed.Fast, Skin = "Winter", Version = 4,
				KeyBindings = { new KeyBindingSetting { Command = "NextUnit", Key = "Ctrl+N" } }
			};

			var copy = Serializer.Read<GeneralSettings>(new MemoryStream(Xml(original)));

			Assert.IsTrue(copy.Fullscreen);
			Assert.AreEqual(1920, copy.Width);
			Assert.AreEqual(1080, copy.Height);
			Assert.AreEqual("fr", copy.Language);
			Assert.IsTrue(copy.ShowFps);
			Assert.IsTrue(copy.ShowDebugInfo);
			Assert.IsTrue(copy.HasWindowPosition);
			Assert.AreEqual(-1200, copy.WindowX);
			Assert.AreEqual(40, copy.WindowY);
			Assert.AreEqual(AISpeed.Fast, copy.AISpeed);
			Assert.AreEqual("Winter", copy.Skin);
			Assert.AreEqual(1, copy.KeyBindings.Count);
			Assert.AreEqual("NextUnit", copy.KeyBindings[0].Command);
			Assert.AreEqual("Ctrl+N", copy.KeyBindings[0].Key);
			Assert.AreEqual(4, copy.Version);
		}

		[TestMethod]
		public void Load_ReadsTheSettingsFile()
		{
			FileContains(SettingsFile, Xml(new GeneralSettings { Width = 1280, Height = 720, Version = 1 }));

			var settings = _manager.Load<GeneralSettings>();

			Assert.AreEqual(1280, settings.Width);
			Assert.AreEqual(720, settings.Height);
			Assert.AreEqual(Folder, _manager.Directory);
			A.CallTo(() => _fileSystem.Create(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Load_NoFileAnywhere_ReturnsCurrentDefaults()
		{
			var settings = _manager.Load<GeneralSettings>();

			Assert.AreEqual(800, settings.Width);
			Assert.AreEqual(4, settings.Version);
			A.CallTo(() => _fileSystem.Create(A<string>._)).MustNotHaveHappened();
			Assert.AreEqual(0, _log.Entries.Count, "a first run is not a problem");
		}

		[TestMethod]
		public void Load_NoLegacyFolder_ReturnsDefaults()
		{
			A.CallTo(() => _fileSystem.OpenRead(SettingsFile)).Throws(new DirectoryNotFoundException());

			var settings = new SettingsManager(_fileSystem, Folder).Load<GeneralSettings>();

			Assert.AreEqual(800, settings.Width);
			A.CallTo(() => _fileSystem.FileExists(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Load_UnreachableFile_ReturnsDefaultsAndLeavesTheFileAlone()
		{
			var problem = new UnauthorizedAccessException();
			A.CallTo(() => _fileSystem.OpenRead(SettingsFile)).Throws(problem);

			var settings = _manager.Load<GeneralSettings>();

			Assert.AreEqual(800, settings.Width);
			A.CallTo(() => _fileSystem.MoveFile(A<string>._, A<string>._, A<bool>._)).MustNotHaveHappened();
			A.CallTo(() => _fileSystem.FileExists(LegacyFile)).MustNotHaveHappened();
			var warning = _log.SingleWarning();
			Assert.AreSame(problem, warning.Exception);
			StringAssert.Contains(warning.Message, SettingsFile);
		}

		[TestMethod]
		public void Load_CorruptFile_IsKeptAside_AndDefaultsAreUsed()
		{
			FileContains(SettingsFile, "<GeneralSettings><Width>12");

			var settings = _manager.Load<GeneralSettings>();

			Assert.AreEqual(800, settings.Width);
			A.CallTo(() => _fileSystem.MoveFile(SettingsFile, SettingsFile + ".corrupt", true)).MustHaveHappenedOnceExactly();
			var warning = _log.SingleWarning();
			Assert.IsNotNull(warning.Exception);
			StringAssert.Contains(warning.Message, SettingsFile);
			StringAssert.Contains(warning.Message, ".corrupt");
		}

		[TestMethod]
		public void Load_CorruptFileThatCantBeMoved_StillReturnsDefaults()
		{
			FileContains(SettingsFile, "not xml");
			A.CallTo(() => _fileSystem.MoveFile(A<string>._, A<string>._, A<bool>._)).Throws(new IOException());

			Assert.AreEqual(800, _manager.Load<GeneralSettings>().Width);
			Assert.AreEqual(2, _log.Warnings.Count(), "unreadable, then couldn't be kept");
			Assert.IsInstanceOfType<IOException>(_log.Warnings.Last().Exception);
		}

		[TestMethod]
		public void Load_MigratesTheOldFileFromTheGameFolder()
		{
			// Written by an older version: no Version element, kept in the install folder.
			FileContains(LegacyFile, "<?xml version=\"1.0\"?><GeneralSettings><Fullscreen>true</Fullscreen><Width>1024</Width><Height>768</Height><Language>fr</Language></GeneralSettings>");
			var written = CaptureSave();

			var settings = _manager.Load<GeneralSettings>();

			Assert.IsTrue(settings.Fullscreen);
			Assert.AreEqual(1024, settings.Width);
			Assert.AreEqual("fr", settings.Language);
			Assert.IsFalse(settings.ShowFps, "fields added later have their defaults");
			Assert.AreEqual(4, settings.Version, "upgraded to the current version");

			A.CallTo(() => _fileSystem.CreateDirectory(Folder)).MustHaveHappenedOnceExactly();
			A.CallTo(() => _fileSystem.MoveFile(TemporaryFile, SettingsFile, true)).MustHaveHappenedOnceExactly();
			var copy = Read(written);
			Assert.AreEqual(1024, copy.Width);
			Assert.AreEqual(4, copy.Version);
		}

		[TestMethod]
		public void Load_MigrationThatCantBeSaved_StillUsesTheOldSettings()
		{
			FileContains(LegacyFile, Xml(new GeneralSettings { Width = 1024 }));
			A.CallTo(() => _fileSystem.Create(A<string>._)).Throws(new UnauthorizedAccessException());

			Assert.AreEqual(1024, _manager.Load<GeneralSettings>().Width);
			Assert.IsInstanceOfType<UnauthorizedAccessException>(_log.SingleWarning().Exception);
		}

		[TestMethod]
		public void Load_UnreadableOldFile_ReturnsDefaults()
		{
			FileContains(LegacyFile, "garbage");

			var settings = _manager.Load<GeneralSettings>();

			Assert.AreEqual(800, settings.Width);
			A.CallTo(() => _fileSystem.Create(A<string>._)).MustNotHaveHappened();
			StringAssert.Contains(_log.SingleWarning().Message, LegacyFile);
		}

		[TestMethod]
		public void Load_AnUnversionedFile_IsUpgraded()
		{
			FileContains(SettingsFile, Xml(new GeneralSettings { Width = 1024, Version = 0 }));

			var settings = _manager.Load<GeneralSettings>();

			Assert.AreEqual(4, settings.Version);
			Assert.AreEqual(1024, settings.Width);
		}

		[TestMethod]
		public void Load_AVersion1File_GetsTheNormalAISpeed()
		{
			// Written before the AI speed option (#22): no AISpeed element.
			FileContains(SettingsFile, "<?xml version=\"1.0\"?><GeneralSettings><Version>1</Version><Width>1024</Width><Height>768</Height></GeneralSettings>");

			var settings = _manager.Load<GeneralSettings>();

			Assert.AreEqual(AISpeed.Normal, settings.AISpeed);
			Assert.AreEqual(1024, settings.Width);
			Assert.AreEqual(4, settings.Version);
		}

		[TestMethod]
		public void Load_AVersion2File_HasNoSkin()
		{
			// Written before skins (#139): no Skin element.
			FileContains(SettingsFile, "<?xml version=\"1.0\"?><GeneralSettings><Version>2</Version><Width>1024</Width><Height>768</Height><AISpeed>Fast</AISpeed></GeneralSettings>");

			var settings = _manager.Load<GeneralSettings>();

			Assert.AreEqual("", settings.Skin);
			Assert.AreEqual(AISpeed.Fast, settings.AISpeed);
			Assert.AreEqual(4, settings.Version);
		}

		[TestMethod]
		public void Load_AVersion3File_HasNoKeyBindings()
		{
			// Written before key bindings (#194): no KeyBindings element.
			FileContains(SettingsFile, "<?xml version=\"1.0\"?><GeneralSettings><Version>3</Version><Width>1024</Width><Height>768</Height><Skin>Winter</Skin></GeneralSettings>");

			var settings = _manager.Load<GeneralSettings>();

			Assert.AreEqual(0, settings.KeyBindings.Count);
			Assert.AreEqual("Winter", settings.Skin);
			Assert.AreEqual(4, settings.Version);
		}

		[TestMethod]
		public void Load_KeepsTheKeyBindings()
		{
			FileContains(SettingsFile, "<?xml version=\"1.0\"?><GeneralSettings><Version>4</Version>"
				+ "<KeyBindings><KeyBindingSetting><Command>NextUnit</Command><Key>Ctrl+N</Key></KeyBindingSetting></KeyBindings></GeneralSettings>");

			var settings = _manager.Load<GeneralSettings>();

			Assert.AreEqual(1, settings.KeyBindings.Count, "the list isn't doubled by the constructor's empty one");
			Assert.AreEqual("NextUnit", settings.KeyBindings[0].Command);
			Assert.AreEqual("Ctrl+N", settings.KeyBindings[0].Key);
		}

		[TestMethod]
		public void Load_AFileFromANewerGame_KeepsItsVersion()
		{
			FileContains(SettingsFile, Xml(new GeneralSettings { Width = 1024, Version = 7 }));

			Assert.AreEqual(7, _manager.Load<GeneralSettings>().Version);
		}

		[TestMethod]
		public void Save_WritesATemporaryFileThenReplacesTheOldOne()
		{
			var written = CaptureSave();

			_manager.Save(new GeneralSettings { Language = "fr" });

			A.CallTo(() => _fileSystem.CreateDirectory(Folder)).MustHaveHappenedOnceExactly()
				.Then(A.CallTo(() => _fileSystem.Create(TemporaryFile)).MustHaveHappenedOnceExactly())
				.Then(A.CallTo(() => _fileSystem.MoveFile(TemporaryFile, SettingsFile, true)).MustHaveHappenedOnceExactly());
			var copy = Read(written);
			Assert.AreEqual("fr", copy.Language);
			Assert.AreEqual(4, copy.Version, "the current version is recorded");
		}

		[TestMethod]
		public void Save_Failure_RemovesTheTemporaryFile_AndPassesTheErrorOn()
		{
			CaptureSave();
			A.CallTo(() => _fileSystem.MoveFile(TemporaryFile, SettingsFile, true)).Throws(new IOException("Disk full."));

			Assert.ThrowsExactly<IOException>(() => _manager.Save(new GeneralSettings()));

			A.CallTo(() => _fileSystem.DeleteFile(TemporaryFile)).MustHaveHappenedOnceExactly();
		}

		[TestMethod]
		public void Save_FailureCleanupErrors_DontHideTheRealError()
		{
			A.CallTo(() => _fileSystem.Create(A<string>._)).Throws(new UnauthorizedAccessException("Access denied."));
			A.CallTo(() => _fileSystem.DeleteFile(A<string>._)).Throws(new IOException());

			Assert.ThrowsExactly<UnauthorizedAccessException>(() => _manager.Save(new GeneralSettings()));
			var warning = _log.SingleWarning();
			Assert.IsInstanceOfType<IOException>(warning.Exception);
			StringAssert.Contains(warning.Message, TemporaryFile);
		}

		[TestMethod]
		public void TrySave_ReportsWhyItFailed()
		{
			A.CallTo(() => _fileSystem.Create(A<string>._)).Throws(new UnauthorizedAccessException("Access denied."));

			Assert.IsFalse(_manager.TrySave(new GeneralSettings(), out var error));
			Assert.AreEqual("Access denied.", error);
			var warning = _log.SingleWarning();
			Assert.IsInstanceOfType<UnauthorizedAccessException>(warning.Exception);
			StringAssert.Contains(warning.Message, "settings");
		}

		[TestMethod]
		public void TrySave_Succeeds()
		{
			CaptureSave();

			Assert.IsTrue(_manager.TrySave(new GeneralSettings(), out var error));
			Assert.IsNull(error);
			Assert.AreEqual(0, _log.Entries.Count);
		}

		[TestMethod]
		public void PlainTypes_CanBeSavedToo()
		{
			var written = new MemoryStream();
			A.CallTo(() => _fileSystem.Create(Path.Combine(Folder, "String.xml.tmp"))).Returns(written);

			_manager.Save("hello");

			Assert.AreEqual("hello", Serializer.Read<string>(new MemoryStream(written.ToArray())));
		}
	}
}
