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
		internal static string MapsDirectory { get; } = Path.Combine(ContentDirectory, "Maps");

		/// <summary>The user's own settings folder: <c>%LOCALAPPDATA%\TBS</c>.</summary>
		internal static string SettingsDirectory { get; } = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "TBS");

		/// <summary>Where older versions kept settings, inside the game's folder; migrated on first run.</summary>
		internal static string LegacySettingsDirectory { get; } = Path.Combine(ContentDirectory, "Settings");
		internal static string UnitsFile { get; } = Path.Combine(ContentDirectory, "Units.xml");

		/// <summary>The AI's decision rules, one <c>&lt;decision name&gt;.json</c> file per decision (#31).</summary>
		internal static string AIDirectory { get; } = Path.Combine(ContentDirectory, "AI");

		/// <summary>
		/// Whether a user-typed map name can safely be used as a file name.
		/// </summary>
		public static bool IsValidMapName(string mapName)
		{
			return !string.IsNullOrWhiteSpace(mapName)
				&& mapName.Trim() == mapName
				&& !mapName.EndsWith(".")
				&& mapName.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
		}
	}
}
