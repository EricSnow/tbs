using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class CrashReportTests
	{
		private const string LogsFolder = @"C:\Users\Player\AppData\Local\TBS\logs";

		private ListLogger<CrashReport> _log;
		private List<(string Title, string Text)> _messages;
		private CrashReport _report;

		[TestInitialize]
		public void SetUp()
		{
			_log = new ListLogger<CrashReport>();
			_messages = new List<(string, string)>();
			_report = new CrashReport(_log, LogsFolder, (title, text) => _messages.Add((title, text)));
		}

		[TestMethod]
		public void Report_LogsTheErrorAsCritical()
		{
			var error = new InvalidOperationException("Boom");

			_report.Report(error);

			Assert.AreEqual(1, _log.Entries.Count);
			Assert.AreEqual(LogLevel.Critical, _log.Entries[0].Level);
			Assert.AreSame(error, _log.Entries[0].Exception);
		}

		[TestMethod]
		public void Report_TellsThePlayerWhereTheLogsAre()
		{
			_report.Report(new InvalidOperationException("Boom"));

			Assert.AreEqual(1, _messages.Count);
			Assert.AreEqual("TBS has stopped", _messages[0].Title);
			StringAssert.Contains(_messages[0].Text, "the game has to close");
			StringAssert.Contains(_messages[0].Text, LogsFolder);
		}

		[TestMethod]
		public void Report_OnlyTheFirstCrash()
		{
			_report.Report(new InvalidOperationException("First"));
			_report.Report(new InvalidOperationException("Second"));

			Assert.AreEqual(1, _log.Entries.Count);
			Assert.AreEqual(1, _messages.Count);
		}

		[TestMethod]
		public void Report_WithoutAnException_StillLogsAndTellsThePlayer()
		{
			_report.Report(null);

			Assert.AreEqual(LogLevel.Critical, _log.Entries[0].Level);
			Assert.AreEqual(1, _messages.Count);
		}

		[TestMethod]
		public void Report_WhenLoggingFails_StillTellsThePlayer()
		{
			var report = new CrashReport(new ThrowingLogger(), LogsFolder, (title, text) => _messages.Add((title, text)));

			Assert.ThrowsExactly<InvalidOperationException>(() => report.Report(new ArgumentException()));

			Assert.AreEqual(1, _messages.Count);
		}

		[TestMethod]
		public void Constructor_NeedsALoggerAndAWayToShowMessages()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => new CrashReport(null, LogsFolder, (title, text) => { }));
			Assert.ThrowsExactly<ArgumentNullException>(() => new CrashReport(_log, LogsFolder, null));
		}

		private sealed class ThrowingLogger : ILogger
		{
			public IDisposable BeginScope<TState>(TState state) where TState : notnull => null;
			public bool IsEnabled(LogLevel logLevel) => true;
			public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter) =>
				throw new InvalidOperationException("The log can't be written.");
		}
	}
}
