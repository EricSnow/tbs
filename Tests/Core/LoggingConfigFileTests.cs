using System;
using System.IO;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.IO;
using TBS.Core.Settings;

namespace TBS.Tests.Core
{
	[TestClass]
	public class LoggingConfigFileTests
	{
		private const string DefaultFile = @"C:\Game\Content\logging.json";
		private const string UserFolder = @"C:\Users\Player\AppData\Local\TBS";
		private static readonly string UserFile = Path.Combine(UserFolder, "logging.json");

		private IFileSystem _files;

		[TestInitialize]
		public void SetUp()
		{
			_files = A.Fake<IFileSystem>();
			A.CallTo(() => _files.FileExists(DefaultFile)).Returns(true);
			A.CallTo(() => _files.ReadLines(DefaultFile)).Returns(new[] { "{", "}" });
		}

		[TestMethod]
		public void Prepare_CopiesTheDefaultTheFirstTime()
		{
			var path = LoggingConfigFile.Prepare(_files, DefaultFile, UserFile, out var problem);

			Assert.AreEqual(UserFile, path);
			Assert.IsNull(problem);
			A.CallTo(() => _files.CreateDirectory(UserFolder)).MustHaveHappened();
			A.CallTo(() => _files.WriteAllText(UserFile, "{\r\n}\r\n")).MustHaveHappenedOnceExactly();
		}

		[TestMethod]
		public void Prepare_KeepsThePlayersFile()
		{
			A.CallTo(() => _files.FileExists(UserFile)).Returns(true);

			var path = LoggingConfigFile.Prepare(_files, DefaultFile, UserFile, out var problem);

			Assert.AreEqual(UserFile, path);
			Assert.IsNull(problem);
			A.CallTo(() => _files.WriteAllText(A<string>._, A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Prepare_WithoutADefault_GivesThePlayersPath()
		{
			A.CallTo(() => _files.FileExists(DefaultFile)).Returns(false);

			var path = LoggingConfigFile.Prepare(_files, DefaultFile, UserFile, out var problem);

			Assert.AreEqual(UserFile, path);
			Assert.IsNull(problem);
			A.CallTo(() => _files.WriteAllText(A<string>._, A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void Prepare_WhenTheCopyFails_UsesTheDefaultAndSaysWhy()
		{
			A.CallTo(() => _files.WriteAllText(UserFile, A<string>._)).Throws(new UnauthorizedAccessException("Access denied."));

			var path = LoggingConfigFile.Prepare(_files, DefaultFile, UserFile, out var problem);

			Assert.AreEqual(DefaultFile, path);
			Assert.AreEqual("Access denied.", problem);
		}

		[TestMethod]
		public void Prepare_WhenTheDefaultCantBeRead_UsesTheDefaultPathAndSaysWhy()
		{
			A.CallTo(() => _files.ReadLines(DefaultFile)).Throws(new IOException("Locked."));

			var path = LoggingConfigFile.Prepare(_files, DefaultFile, UserFile, out var problem);

			Assert.AreEqual(DefaultFile, path);
			Assert.AreEqual("Locked.", problem);
		}
	}
}
