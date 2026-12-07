using System;
using System.IO;

namespace TBS.Core
{
	/// <summary>
	/// Locations of the raw data files the game reads and writes at runtime.
	/// Paths are anchored to the executable's folder rather than the current
	/// working directory, so the game works however it is launched.
	/// </summary>
	static class GamePaths
	{
		public const string MapExtension = ".txt";

		public static string ContentDirectory { get; } = Path.Combine(AppContext.BaseDirectory, "Content");
		public static string MapsDirectory { get; } = Path.Combine(ContentDirectory, "Maps");

		/// <summary>The user's own settings folder: <c>%LOCALAPPDATA%\TBS</c>.</summary>
		public static string SettingsDirectory { get; } = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "TBS");

		/// <summary>Where older versions kept settings, inside the game's folder; migrated on first run.</summary>
		public static string LegacySettingsDirectory { get; } = Path.Combine(ContentDirectory, "Settings");
		public static string UnitsFile { get; } = Path.Combine(ContentDirectory, "Units.xml");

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
