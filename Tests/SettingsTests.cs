using System;
using System.IO;
using System.Text;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.IO;
using TBS.Settings;

namespace TBS.Tests
{
	[TestClass]
	public class SettingsTests
	{
		private const string Folder = @"C:\Game\Settings";
		private static readonly string SettingsFile = Path.Combine(Folder, "GeneralSettings.xml");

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
		}

		[TestMethod]
		public void SettingsFromBeforeTheOverlayOptions_LoadWithTheOverlayOff()
		{
			const string oldFile = "<?xml version=\"1.0\"?><GeneralSettings><Fullscreen>true</Fullscreen><Width>1024</Width><Height>768</Height><Language>fr</Language></GeneralSettings>";

			var settings = Serializer.Read<GeneralSettings>(new MemoryStream(Encoding.UTF8.GetBytes(oldFile)));

			Assert.AreEqual(1024, settings.Width);
			Assert.IsFalse(settings.ShowFps);
			Assert.IsFalse(settings.ShowDebugInfo);
		}

		[TestMethod]
		public void Serializer_RoundTrip()
		{
			var original = new GeneralSettings { Fullscreen = true, Width = 1920, Height = 1080, Language = "fr", ShowFps = true, ShowDebugInfo = true };
			var stream = new MemoryStream();

			Serializer.Write(original, stream);
			stream.Position = 0;
			var copy = Serializer.Read<GeneralSettings>(stream);

			Assert.IsTrue(copy.Fullscreen);
			Assert.AreEqual(1920, copy.Width);
			Assert.AreEqual(1080, copy.Height);
			Assert.AreEqual("fr", copy.Language);
			Assert.IsTrue(copy.ShowFps);
			Assert.IsTrue(copy.ShowDebugInfo);
		}

		[TestMethod]
		public void Load_ReadsTheSettingsFile()
		{
			var fileSystem = A.Fake<IFileSystem>();
			var stream = new MemoryStream();
			Serializer.Write(new GeneralSettings { Width = 1280, Height = 720 }, stream);
			var bytes = stream.ToArray();
			A.CallTo(() => fileSystem.OpenRead(SettingsFile)).ReturnsLazily(() => new MemoryStream(bytes));
			var manager = new SettingsManager(fileSystem, Folder);

			var settings = manager.Load<GeneralSettings>();

			Assert.AreEqual(1280, settings.Width);
			Assert.AreEqual(720, settings.Height);
			Assert.AreEqual(Folder, manager.Directory);
		}

		[TestMethod]
		public void Load_MissingFile_ReturnsDefaults()
		{
			var fileSystem = A.Fake<IFileSystem>();
			A.CallTo(() => fileSystem.OpenRead(A<string>._)).Throws(new FileNotFoundException());

			var settings = new SettingsManager(fileSystem, Folder).Load<GeneralSettings>();

			Assert.AreEqual(800, settings.Width);
		}

		[TestMethod]
		public void Load_CorruptFile_ReturnsDefaults()
		{
			var fileSystem = A.Fake<IFileSystem>();
			A.CallTo(() => fileSystem.OpenRead(SettingsFile))
				.ReturnsLazily(() => new MemoryStream(Encoding.UTF8.GetBytes("<GeneralSettings><Width>12")));

			var settings = new SettingsManager(fileSystem, Folder).Load<GeneralSettings>();

			Assert.AreEqual(800, settings.Width);
		}

		[TestMethod]
		public void Save_CreatesTheFolderAndWritesTheFile()
		{
			var fileSystem = A.Fake<IFileSystem>();
			var written = new MemoryStream();
			A.CallTo(() => fileSystem.Create(SettingsFile)).Returns(written);

			new SettingsManager(fileSystem, Folder).Save(new GeneralSettings { Language = "fr" });

			A.CallTo(() => fileSystem.CreateDirectory(Folder)).MustHaveHappenedOnceExactly()
				.Then(A.CallTo(() => fileSystem.Create(SettingsFile)).MustHaveHappenedOnceExactly());
			var copy = Serializer.Read<GeneralSettings>(new MemoryStream(written.ToArray()));
			Assert.AreEqual("fr", copy.Language);
		}

		[TestMethod]
		public void Save_PassesOnWriteErrors()
		{
			var fileSystem = A.Fake<IFileSystem>();
			A.CallTo(() => fileSystem.Create(A<string>._)).Throws(new UnauthorizedAccessException());

			Assert.ThrowsExactly<UnauthorizedAccessException>(() =>
				new SettingsManager(fileSystem, Folder).Save(new GeneralSettings()));
		}
	}
}
