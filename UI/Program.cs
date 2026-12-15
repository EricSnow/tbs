using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using TBS.Core;
using TBS.Core.Settings;
using TBS.UI.Logging;

namespace TBS.UI
{
	/// <summary>
	/// The main class.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Entry point that starts the game.")]
	internal static class Program
	{
		/// <summary>
		/// The main entry point for the application.
		/// </summary>
		[STAThread]
		static void Main()
		{
			var configFile = LoggingConfigFile.Prepare(out var configProblem);
			using (var logging = GameLogging.Create(configFile, GamePaths.LogsDirectory, configProblem))
			{
				var log = logging.CreateLogger(typeof(Program).FullName);
				log.LogInformation("TBS {Version} starting", typeof(Program).Assembly.GetName().Version);

				// Errors on other threads end the game through UnhandledException; the
				// log file is written as each line is logged, so nothing is lost.
				var crash = new CrashReport(log, GamePaths.LogsDirectory, NativeMethods.ShowError);
				AppDomain.CurrentDomain.UnhandledException += (sender, e) => crash.Report(e.ExceptionObject as Exception);
				try
				{
					using (var game = new TbsGame(logging))
						game.Run();
					log.LogInformation("TBS closed");
				}
				catch (Exception e)
				{
					crash.Report(e);
					Environment.ExitCode = 1;
				}
			}
		}
	}
}
