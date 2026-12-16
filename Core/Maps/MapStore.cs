using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using TBS.Core.IO;
using TBS.Core.Localization;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Core.Maps
{
	/// <summary>
	/// The map files: listing, loading, creating, saving and deleting them.
	/// Maps come from two folders: the ones bundled with the game, which are never
	/// changed, and the user's own. A user map hides a bundled map of the same name,
	/// so editing a bundled map saves a copy in the user's folder.
	/// </summary>
	public class MapStore
	{
		private readonly IFileSystem _fileSystem;
		private readonly ILogger<MapStore> _log;
		private readonly string _bundledDirectory;
		private readonly string _userDirectory;

		/// <summary>
		/// The maps bundled in the game's Content/Maps folder and the user's maps in
		/// <c>%LOCALAPPDATA%\TBS\Maps</c>.
		/// </summary>
		public MapStore()
			: this(NullLogger<MapStore>.Instance)
		{
		}

		/// <summary>
		/// The bundled maps and the user's maps (see <see cref="MapStore()"/>), logging
		/// problems that don't stop a save to <paramref name="log"/>.
		/// </summary>
		public MapStore(ILogger<MapStore> log)
			: this(PhysicalFileSystem.Instance, GamePaths.MapsDirectory, GamePaths.UserMapsDirectory, log)
		{
		}

		internal MapStore(IFileSystem fileSystem, string bundledDirectory, string userDirectory, ILogger<MapStore> log = null)
		{
			_fileSystem = fileSystem;
			_log = log ?? NullLogger<MapStore>.Instance;
			_bundledDirectory = bundledDirectory;
			_userDirectory = userDirectory;
		}

		/// <summary>
		/// Path of the file a map is read from: the user's map if there is one,
		/// otherwise the bundled map (whether or not it exists).
		/// </summary>
		internal string PathFor(string mapName)
		{
			var userPath = UserPathFor(mapName);
			return _fileSystem.FileExists(userPath) ? userPath : BundledPathFor(mapName);
		}

		/// <summary>Path of the user's file for a map name, where maps are created and saved.</summary>
		internal string UserPathFor(string mapName)
		{
			return Path.Combine(_userDirectory, mapName + GamePaths.MapExtension);
		}

		private string BundledPathFor(string mapName)
		{
			return Path.Combine(_bundledDirectory, mapName + GamePaths.MapExtension);
		}

		/// <summary>
		/// Names (without extension) of every map in both folders, each once, sorted alphabetically.
		/// Names are compared ignoring case, as on Windows; the user's spelling wins.
		/// </summary>
		public string[] GetMapNames()
		{
			return MapNamesIn(_userDirectory)
				.Concat(MapNamesIn(_bundledDirectory))
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
				.ToArray();
		}

		private IEnumerable<string> MapNamesIn(string directory)
		{
			if (!_fileSystem.DirectoryExists(directory))
				return Enumerable.Empty<string>();

			return _fileSystem.GetFiles(directory, "*" + GamePaths.MapExtension)
				.Select(f => Path.GetFileNameWithoutExtension(f));
		}

		/// <summary>Whether a map with this name exists, in either folder.</summary>
		public bool Exists(string mapName)
		{
			return IsUserMap(mapName) || IsBundledMap(mapName);
		}

		/// <summary>
		/// Whether the user has their own map with this name: one they created, or their
		/// saved copy of a bundled map. Only these can be deleted.
		/// </summary>
		public bool IsUserMap(string mapName)
		{
			return _fileSystem.FileExists(UserPathFor(mapName));
		}

		/// <summary>
		/// Whether the game ships a map with this name. It stays available after the
		/// user's copy of it is deleted.
		/// </summary>
		public bool IsBundledMap(string mapName)
		{
			return _fileSystem.FileExists(BundledPathFor(mapName));
		}

		/// <summary>
		/// Loads a map. See <see cref="Map.Parse(string, IEnumerable{string}, Terrain[], UnitCatalog, Func{int, int, Player})"/>.
		/// </summary>
		/// <exception cref="IOException">The file could not be read.</exception>
		/// <exception cref="InvalidDataException">The file is not a valid map.</exception>
		public Map Load(string mapName, Terrain[] terrainTypes, UnitCatalog catalog, Func<int, int, Player> createPlayer)
		{
			return Map.Parse(mapName, _fileSystem.ReadLines(PathFor(mapName)), terrainTypes, catalog, createPlayer);
		}

		/// <summary>
		/// Creates a map file of plains for two players in the user's folder, creating
		/// the folder if needed.
		/// </summary>
		public void Create(string mapName, int width, int height)
		{
			_fileSystem.CreateDirectory(_userDirectory);
			_fileSystem.WriteAllText(UserPathFor(mapName), NewMapText(mapName, width, height));
		}

		/// <summary>
		/// Saves a map in the user's folder, replacing the user's file for it if there is
		/// one; a bundled map is never changed, the user's copy hides it instead. The lines are first checked with
		/// <see cref="Map.Parse(string, IEnumerable{string}, Terrain[], UnitCatalog, Func{int, int, Player})"/>, so an invalid map is never written; the file is
		/// then written next to the old one and replaces it, so a failed save leaves
		/// the old file as it was.
		/// </summary>
		/// <remarks>
		/// When the map was renamed, the user's file under the previous name is deleted
		/// only after the new file is written, so a failed save loses nothing. A bundled
		/// map under the previous name stays (it can't be deleted), and shows again if
		/// the user's copy of it was the file renamed.
		/// </remarks>
		/// <param name="mapName">The map's name, which is also its file name.</param>
		/// <param name="lines">The map file's lines, for example from <see cref="MapDocument.ToLines"/>.</param>
		/// <param name="terrainTypes">The terrain table, to check the terrain.</param>
		/// <param name="catalog">The unit types, to check the units.</param>
		/// <param name="previousName">The name the map was opened or last saved under, if it was renamed since; otherwise null.</param>
		/// <returns>False when the map was saved under its new name but the file under the previous name could not be deleted.</returns>
		/// <exception cref="InvalidDataException">The lines are not a valid map; nothing was written.</exception>
		/// <exception cref="IOException">
		/// The file could not be written, or the map was renamed and another map has the
		/// new name; the old file is unchanged.
		/// </exception>
		public bool Save(string mapName, IReadOnlyList<string> lines, Terrain[] terrainTypes, UnitCatalog catalog, string previousName = null)
		{
			Map.Parse(mapName, lines, terrainTypes, catalog, (index, version) => new Player(index + 1, version));
			previousName ??= mapName;
			if (IsTakenByAnotherMap(mapName, previousName))
				throw new IOException(string.Format(Strings.CreateMap_AlreadyExists, mapName));

			var path = UserPathFor(mapName);
			var temporary = path + ".tmp";
			_fileSystem.CreateDirectory(_userDirectory);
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
				catch (Exception e)
				{
					// Leave it; the next save overwrites it.
					_log.LogWarning(e, "The temporary map file {Path} couldn't be deleted", temporary);
				}
				throw;
			}

			// A change of case alone writes the same file on Windows: deleting it would lose the map.
			if (string.Equals(mapName, previousName, StringComparison.OrdinalIgnoreCase) || !IsUserMap(previousName))
				return true;
			try
			{
				_fileSystem.DeleteFile(UserPathFor(previousName));
				return true;
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				// The map is saved under its new name; the old file just stays as a second map.
				_log.LogWarning(e, "The map {Map} was renamed to {NewName}, but its old file couldn't be deleted", previousName, mapName);
				return false;
			}
		}

		/// <summary>
		/// Whether another map already has this name, so the map called
		/// <paramref name="currentName"/> can't be renamed to it. Names are compared
		/// ignoring case, as on Windows, so changing only the case is allowed.
		/// </summary>
		public bool IsTakenByAnotherMap(string mapName, string currentName)
		{
			return !string.Equals(mapName, currentName, StringComparison.OrdinalIgnoreCase) && Exists(mapName);
		}

		/// <summary>
		/// Deletes the user's map. If it was a copy of a bundled map, the bundled map is
		/// used again.
		/// </summary>
		/// <exception cref="InvalidOperationException">The user has no map with this name; bundled maps can't be deleted.</exception>
		public void Delete(string mapName)
		{
			if (!IsUserMap(mapName))
				throw new InvalidOperationException($"\"{mapName}\" is not one of the user's maps; bundled maps can't be deleted.");

			_fileSystem.DeleteFile(UserPathFor(mapName));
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
