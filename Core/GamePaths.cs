using System;
using System.IO;

namespace TBS.Core
{
	/// <summary>
	/// Locations of the raw data files the game reads and writes at runtime.
	/// Paths are anchored to the executable's folder rather than the current
	/// working directory, so the game works however it is launched.
	/// </summary>
	public static class GamePaths
	{
		internal const string MapExtension = ".txt";

		internal static string ContentDirectory { get; } = Path.Combine(AppContext.BaseDirectory, "Content");
		/// <summary>The maps that ship with the game; the game never writes here.</summary>
		internal static string MapsDirectory { get; } = Path.Combine(ContentDirectory, "Maps");

		/// <summary>The user's own settings folder: <c>%LOCALAPPDATA%\TBS</c>.</summary>
		internal static string SettingsDirectory { get; } = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "TBS");

		/// <summary>
		/// The maps the user creates or edits: <c>%LOCALAPPDATA%\TBS\Maps</c>. Kept out of the game's
		/// folder so they survive reinstalling it, and saving works when that folder is read-only.
		/// </summary>
		internal static string UserMapsDirectory { get; } = Path.Combine(SettingsDirectory, "Maps");

		/// <summary>The game's log files: <c>%LOCALAPPDATA%\TBS\logs</c> (#88).</summary>
		public static string LogsDirectory { get; } = Path.Combine(SettingsDirectory, "logs");

		/// <summary>The player's logging levels: <c>%LOCALAPPDATA%\TBS\logging.json</c>, copied from the default on first run.</summary>
		internal static string LoggingConfigFile { get; } = Path.Combine(SettingsDirectory, "logging.json");

		/// <summary>The logging levels the game ships with.</summary>
		internal static string DefaultLoggingConfigFile { get; } = Path.Combine(ContentDirectory, "logging.json");

		/// <summary>Where older versions kept settings, inside the game's folder; migrated on first run.</summary>
		internal static string LegacySettingsDirectory { get; } = Path.Combine(ContentDirectory, "Settings");
		internal static string UnitsFile { get; } = Path.Combine(ContentDirectory, "Units.xml");

		/// <summary>The AI's decision rules, one <c>&lt;decision name&gt;.json</c> file per decision (#31).</summary>
		internal static string AIDirectory { get; } = Path.Combine(ContentDirectory, "AI");

		/// <summary>
		/// Whether a user-typed map name can safely be used as a file name and as the
		/// map's title, the file's first line (which map files would skip as a comment
		/// if it started with '#').
		/// </summary>
		public static bool IsValidMapName(string mapName)
		{
			return !string.IsNullOrWhiteSpace(mapName)
				&& mapName.Trim() == mapName
				&& !mapName.StartsWith("#")
				&& !mapName.EndsWith(".")
				&& mapName.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
		}
	}
}
