using System;
using System.Threading;
using Microsoft.Extensions.Logging;
using TBS.Core.Localization;

namespace TBS.UI
{
	/// <summary>
	/// What happens when the game crashes (#88): the error is logged, and the player
	/// is told the game has to close and where the log files are, so the crash can
	/// be reported. Only the first crash is reported, since one error can reach
	/// both <see cref="Program"/>'s handler and <see cref="AppDomain.UnhandledException"/>.
	/// </summary>
	internal sealed class CrashReport
	{
		private readonly ILogger _log;
		private readonly string _logsDirectory;
		private readonly Action<string, string> _showMessage;
		private int _reported;

		/// <param name="log">Where the crash is logged.</param>
		/// <param name="logsDirectory">The folder with the log files, for the player.</param>
		/// <param name="showMessage">Shows the player a message, given its title and text.</param>
		public CrashReport(ILogger log, string logsDirectory, Action<string, string> showMessage)
		{
			_log = log ?? throw new ArgumentNullException(nameof(log));
			_logsDirectory = logsDirectory;
			_showMessage = showMessage ?? throw new ArgumentNullException(nameof(showMessage));
		}

		/// <summary>Logs the crash and tells the player, unless a crash was already reported.</summary>
		/// <param name="error">The unhandled error; null if what was thrown isn't an <see cref="Exception"/>.</param>
		public void Report(Exception error)
		{
			// Two threads can crash at once.
			if (Interlocked.Exchange(ref _reported, 1) == 1)
				return;

			// The player is told even if the log can't be written.
			try
			{
				_log.LogCritical(error, "The game crashed");
			}
			finally
			{
				_showMessage(Strings.Crash_Title, string.Format(Strings.Crash_Message, _logsDirectory));
			}
		}
	}
}
