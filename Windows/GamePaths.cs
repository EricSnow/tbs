using System;
using System.IO;
using System.Linq;

namespace TBS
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
		public static string SettingsDirectory { get; } = Path.Combine(ContentDirectory, "Settings");
		public static string UnitsFile { get; } = Path.Combine(ContentDirectory, "Units.xml");

		public static string MapFile(string mapName)
		{
			return Path.Combine(MapsDirectory, mapName + MapExtension);
		}

		/// <summary>
		/// Names (without extension) of every map file, sorted alphabetically.
		/// </summary>
		public static string[] GetMapNames()
		{
			if (!Directory.Exists(MapsDirectory))
				return Array.Empty<string>();

			return Directory.GetFiles(MapsDirectory, "*" + MapExtension)
				.Select(f => Path.GetFileNameWithoutExtension(f))
				.OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
				.ToArray();
		}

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
