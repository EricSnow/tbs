using System;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.UI.Logging;

namespace TBS.Tests.UI.Logging
{
	/// <summary>Writes real log files, in a temporary folder per test.</summary>
	[TestClass]
	public class GameLoggingTests
	{
		private string _folder;
		private string _configFile;
		private string _logsDirectory;

		[TestInitialize]
		public void SetUp()
		{
			_folder = Path.Combine(Path.GetTempPath(), "TBS.Tests", Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(_folder);
			_configFile = Path.Combine(_folder, "logging.json");
			_logsDirectory = Path.Combine(_folder, "logs");
		}

		[TestCleanup]
		public void CleanUp()
		{
			Directory.Delete(_folder, true);
		}

		/// <summary>Logs through a new factory, closes it, and gives the log file's text.</summary>
		private string Log(Action<ILoggerFactory> write, string configProblem = null)
		{
			using (var factory = GameLogging.Create(_configFile, _logsDirectory, configProblem))
				write(factory);
			var files = Directory.GetFiles(_logsDirectory, "tbs-*.log");
			Assert.AreEqual(1, files.Length);
			return File.ReadAllText(files.Single());
		}

		private static void WriteEveryLevel(ILoggerFactory factory, string category)
		{
			var log = factory.CreateLogger(category);
			log.LogDebug("debug from " + category);
			log.LogInformation("information from " + category);
			log.LogWarning("warning from " + category);
		}

		[TestMethod]
		public void Create_WritesToTheLogsFolder_WithTheLevelAndArea()
		{
			var text = Log(factory => factory.CreateLogger("TBS.Core.Maps.MapStore").LogWarning("A map couldn't be saved"));

			StringAssert.Contains(text, "[WRN] TBS.Core.Maps.MapStore: A map couldn't be saved");
		}

		[TestMethod]
		public void Create_ReadsTheLevelForEachArea()
		{
			File.WriteAllText(_configFile, @"{ ""Serilog"": { ""MinimumLevel"": {
				""Default"": ""Warning"", ""Override"": { ""TBS.AI"": ""Debug"" } } } }");

			var text = Log(factory =>
			{
				WriteEveryLevel(factory, "TBS.AI.PurchaseDecision");
				WriteEveryLevel(factory, "TBS.Core.Maps.MapStore");
			});

			StringAssert.Contains(text, "debug from TBS.AI.PurchaseDecision");
			StringAssert.Contains(text, "warning from TBS.Core.Maps.MapStore");
			Assert.IsFalse(text.Contains("information from TBS.Core.Maps.MapStore"), text);
		}

		[TestMethod]
		public void Create_TheDefaultFile_LogsInformationAndAbove()
		{
			File.Copy(TestData.LoggingConfigFile, _configFile);

			var text = Log(factory => WriteEveryLevel(factory, "TBS.Core.Session.GameSession"));

			StringAssert.Contains(text, "information from TBS.Core.Session.GameSession");
			Assert.IsFalse(text.Contains("debug from"), text);
		}

		[TestMethod]
		public void Create_WithoutAFile_LogsInformationAndAbove()
		{
			var text = Log(factory => WriteEveryLevel(factory, "TBS.UI.TbsGame"));

			StringAssert.Contains(text, "information from TBS.UI.TbsGame");
			Assert.IsFalse(text.Contains("debug from"), text);
		}

		[TestMethod]
		public void Create_WithInvalidJson_UsesTheDefaultLevelsAndLogsWhy()
		{
			File.WriteAllText(_configFile, "{ \"Serilog\": ");

			var text = Log(factory => WriteEveryLevel(factory, "TBS.UI.TbsGame"));

			StringAssert.Contains(text, "information from TBS.UI.TbsGame");
			Assert.IsFalse(text.Contains("debug from"), text);
			StringAssert.Contains(text, "[WRN] TBS.UI.Logging.GameLogging: The logging file");
			StringAssert.Contains(text, "couldn't be read, so the default levels are used");
		}

		[TestMethod]
		public void Create_WithAnUnknownLevel_UsesTheDefaultLevelsAndLogsWhy()
		{
			File.WriteAllText(_configFile, @"{ ""Serilog"": { ""MinimumLevel"": { ""Default"": ""Chatty"" } } }");

			var text = Log(factory => WriteEveryLevel(factory, "TBS.UI.TbsGame"));

			StringAssert.Contains(text, "information from TBS.UI.TbsGame");
			StringAssert.Contains(text, "couldn't be read, so the default levels are used");
		}

		[TestMethod]
		public void Create_LogsWhyTheFileCouldntBeCopied()
		{
			var text = Log(factory => { }, "Access denied.");

			StringAssert.Contains(text, "couldn't be copied to the settings folder");
			StringAssert.Contains(text, "Access denied.");
		}
	}
}
