using System;
using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Extensions.Logging;

namespace TBS.UI.Logging
{
	/// <summary>
	/// Builds the game's loggers (#88): Serilog writing one file a day to the logs
	/// folder, with levels per area read from the logging file. Game code only sees
	/// Microsoft.Extensions.Logging, so another provider can replace Serilog here.
	/// </summary>
	internal static class GameLogging
	{
		/// <summary>Log file name; Serilog adds the date before the dot, as in <c>tbs-20261214.log</c>.</summary>
		internal const string FileName = "tbs-.log";

		/// <summary>How many daily files are kept before the oldest is deleted.</summary>
		internal const int FilesKept = 7;

		private const string OutputTemplate =
			"{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";

		/// <summary>
		/// The game's logger factory. Dispose it when the game closes, to flush the file.
		/// A logging file that can't be read never stops the game: the default levels
		/// (Information and above) are used, and the problem is logged as a warning.
		/// </summary>
		/// <param name="configFile">The logging file (a <c>"Serilog"</c> section with <c>"MinimumLevel"</c>).</param>
		/// <param name="logsDirectory">Where the log files go; created if needed.</param>
		/// <param name="configProblem">Why the logging file couldn't be set up, to log; or null.</param>
		public static ILoggerFactory Create(string configFile, string logsDirectory, string configProblem = null)
		{
			LoggerConfiguration configuration;
			string readProblem = null;
			try
			{
				var settings = new ConfigurationBuilder()
					.AddJsonFile(configFile, optional: true, reloadOnChange: false)
					.Build();
				configuration = new LoggerConfiguration().ReadFrom.Configuration(settings);
			}
			catch (Exception e) when (e is InvalidDataException || e is FormatException || e is InvalidOperationException
				|| e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
			{
				configuration = new LoggerConfiguration();
				readProblem = e.Message;
			}

			var logger = configuration
				.WriteTo.File(Path.Combine(logsDirectory, FileName), rollingInterval: RollingInterval.Day,
					retainedFileCountLimit: FilesKept, outputTemplate: OutputTemplate)
				.CreateLogger();
			var factory = new SerilogLoggerFactory(logger, dispose: true);

			var log = factory.CreateLogger(typeof(GameLogging).FullName);
			if (configProblem != null)
				log.LogWarning("The logging file couldn't be copied to the settings folder, so {ConfigFile} is used: {Problem}", configFile, configProblem);
			if (readProblem != null)
				log.LogWarning("The logging file {ConfigFile} couldn't be read, so the default levels are used: {Problem}", configFile, readProblem);
			return factory;
		}
	}
}
