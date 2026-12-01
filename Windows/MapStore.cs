using System;
using System.IO;
using System.Linq;
using System.Text;
using TBS.IO;

namespace TBS
{
	/// <summary>
	/// The map files in the maps folder: listing, loading, creating and deleting them.
	/// </summary>
	class MapStore
	{
		private readonly IFileSystem _fileSystem;
		private readonly string _directory;

		/// <summary>
		/// The maps in the game's Content/Maps folder on disk.
		/// </summary>
		public MapStore()
			: this(PhysicalFileSystem.Instance, GamePaths.MapsDirectory)
		{
		}

		public MapStore(IFileSystem fileSystem, string directory)
		{
			_fileSystem = fileSystem;
			_directory = directory;
		}

		/// <summary>
		/// Path of the file for a map name.
		/// </summary>
		public string PathFor(string mapName)
		{
			return Path.Combine(_directory, mapName + GamePaths.MapExtension);
		}

		/// <summary>
		/// Names (without extension) of every map file, sorted alphabetically.
		/// </summary>
		public string[] GetMapNames()
		{
			if (!_fileSystem.DirectoryExists(_directory))
				return Array.Empty<string>();

			return _fileSystem.GetFiles(_directory, "*" + GamePaths.MapExtension)
				.Select(f => Path.GetFileNameWithoutExtension(f))
				.OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
				.ToArray();
		}

		public bool Exists(string mapName)
		{
			return _fileSystem.FileExists(PathFor(mapName));
		}

		/// <summary>
		/// Loads a map. See <see cref="Map.Parse"/>.
		/// </summary>
		/// <exception cref="IOException">The file could not be read.</exception>
		/// <exception cref="InvalidDataException">The file is not a valid map.</exception>
		public Map Load(string mapName, Terrain[] terrainTypes, Func<int, int, Player> createPlayer)
		{
			return Map.Parse(mapName, _fileSystem.ReadLines(PathFor(mapName)), terrainTypes, createPlayer);
		}

		/// <summary>
		/// Creates a map file of plains for two players, creating the maps folder if needed.
		/// </summary>
		public void Create(string mapName, int width, int height)
		{
			_fileSystem.CreateDirectory(_directory);
			_fileSystem.WriteAllText(PathFor(mapName), NewMapText(mapName, width, height));
		}

		public void Delete(string mapName)
		{
			_fileSystem.DeleteFile(PathFor(mapName));
		}

		/// <summary>
		/// The contents of a new map file: header, players 1 and 2, and all plains.
		/// </summary>
		internal static string NewMapText(string mapName, int width, int height)
		{
			var text = new StringBuilder();
			text.Append("# General information\n\n")
				.Append(mapName).Append('\n')
				.Append(width).Append('\n')
				.Append(height).Append('\n')
				.Append("1\n")
				.Append("2\n")
				.Append("0\n")
				.Append("0\n\n\n")
				.Append("# Terrain\n");
			for (var i = 0; i < height; ++i)
				text.Append('\n').Append('0', width);
			return text.ToString();
		}
	}
}
