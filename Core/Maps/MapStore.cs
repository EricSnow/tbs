using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TBS.Core.IO;
using TBS.Core.Players;

namespace TBS.Core.Maps
{
	/// <summary>
	/// The map files in the maps folder: listing, loading, creating, saving and deleting them.
	/// </summary>
	public class MapStore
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

		internal MapStore(IFileSystem fileSystem, string directory)
		{
			_fileSystem = fileSystem;
			_directory = directory;
		}

		/// <summary>
		/// Path of the file for a map name.
		/// </summary>
		internal string PathFor(string mapName)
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

		/// <summary>Whether a map with this name is saved.</summary>
		public bool Exists(string mapName)
		{
			return _fileSystem.FileExists(PathFor(mapName));
		}

		/// <summary>
		/// Loads a map. See <see cref="Map.Parse(string, IEnumerable{string}, Terrain[], Func{int, int, Player})"/>.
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

		/// <summary>
		/// Saves a map, replacing its file. The lines are first checked with
		/// <see cref="Map.Parse(string, IEnumerable{string}, Terrain[], Func{int, int, Player})"/>, so an invalid map is never written; the file is
		/// then written next to the old one and replaces it, so a failed save leaves
		/// the old file as it was.
		/// </summary>
		/// <param name="mapName">The map's name, which is also its file name.</param>
		/// <param name="lines">The map file's lines, for example from <see cref="MapDocument.ToLines"/>.</param>
		/// <param name="terrainTypes">The terrain table, to check the terrain.</param>
		/// <exception cref="InvalidDataException">The lines are not a valid map; nothing was written.</exception>
		/// <exception cref="IOException">The file could not be written; the old file is unchanged.</exception>
		public void Save(string mapName, IReadOnlyList<string> lines, Terrain[] terrainTypes)
		{
			Map.Parse(mapName, lines, terrainTypes, (index, version) => new Player(index + 1, version));

			var path = PathFor(mapName);
			var temporary = path + ".tmp";
			_fileSystem.CreateDirectory(_directory);
			try
			{
				_fileSystem.WriteAllText(temporary, string.Join("\r\n", lines) + "\r\n");
				_fileSystem.MoveFile(temporary, path, true);
			}
			catch (Exception)
			{
				try
				{
					_fileSystem.DeleteFile(temporary);
				}
				catch (Exception)
				{
					// Leave it; the next save overwrites it.
				}
				throw;
			}
		}

		/// <summary>Deletes a saved map.</summary>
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
