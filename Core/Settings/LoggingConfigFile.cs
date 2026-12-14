using System;
using System.IO;
using TBS.Core.IO;

namespace TBS.Core.Settings
{
	/// <summary>
	/// The file that sets how much the game logs (#88). The game ships a default in
	/// its Content folder; the first run copies it to the player's settings folder,
	/// where it can be edited and survives reinstalling the game.
	/// </summary>
	public static class LoggingConfigFile
	{
		/// <summary>
		/// Makes sure the player has a logging file, copying the default if needed,
		/// and gives the path to read the levels from.
		/// </summary>
		/// <param name="problem">
		/// Why the default couldn't be copied, or null. The levels are then read from
		/// the default file, so logging still works.
		/// </param>
		public static string Prepare(out string problem) =>
			Prepare(PhysicalFileSystem.Instance, GamePaths.DefaultLoggingConfigFile, GamePaths.LoggingConfigFile, out problem);

		internal static string Prepare(IFileSystem files, string defaultFile, string userFile, out string problem)
		{
			problem = null;
			if (files.FileExists(userFile) || !files.FileExists(defaultFile))
				return userFile;

			try
			{
				files.CreateDirectory(Path.GetDirectoryName(userFile));
				files.WriteAllText(userFile, string.Join("\r\n", files.ReadLines(defaultFile)) + "\r\n");
				return userFile;
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				problem = e.Message;
				return defaultFile;
			}
		}
	}
}
