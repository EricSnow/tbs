using System;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using TBS.AI;
using TBS.Core.IO;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Core.Saves
{
	/// <summary>
	/// The player's saved games (#95), one JSON file each: listing, saving, loading and
	/// deleting them. <c>SAVE_FORMAT.md</c> describes the files.
	/// </summary>
	public sealed class SaveStore
	{
		private readonly IFileSystem _fileSystem;
		private readonly string _directory;
		private readonly ILogger<SaveStore> _log;

		/// <summary>The saved games in <c>%LOCALAPPDATA%\TBS\Saves</c>.</summary>
		public SaveStore(ILogger<SaveStore> log = null)
			: this(PhysicalFileSystem.Instance, GamePaths.SavesDirectory, log)
		{
		}

		internal SaveStore(IFileSystem fileSystem, string directory, ILogger<SaveStore> log = null)
		{
			_fileSystem = fileSystem;
			_directory = directory;
			_log = log ?? NullLogger<SaveStore>.Instance;
		}

		internal string PathFor(string name) => Path.Combine(_directory, name + GamePaths.SaveExtension);

		/// <summary>Names (without extension) of the saved games, the latest first.</summary>
		public string[] GetNames()
		{
			if (!_fileSystem.DirectoryExists(_directory))
				return Array.Empty<string>();

			return _fileSystem.GetFiles(_directory, "*" + GamePaths.SaveExtension)
				.OrderByDescending(f => _fileSystem.GetLastWriteTimeUtc(f))
				.Select(f => Path.GetFileNameWithoutExtension(f))
				.ToArray();
		}

		/// <summary>
		/// A name to suggest for saving a game: its map and the day, in the player's
		/// language. A long map name is cut short so that the suggestion can be used.
		/// </summary>
		public static string SuggestName(GameSession session)
		{
			var map = session.MapName;
			var room = GamePaths.MaxMapNameLength - string.Format(Strings.SaveGame_SuggestedName, string.Empty, session.Turn).Length;
			if (map.Length > room)
				map = map.Substring(0, room).TrimEnd();
			return string.Format(Strings.SaveGame_SuggestedName, map, session.Turn);
		}

		/// <summary>
		/// How the Load game screen shows a saved game: by its name, except the autosave
		/// (#179), which shows its map and day in the player's language rather than a file
		/// name. An autosave that can't be read shows its name; loading it then says why.
		/// </summary>
		public string DisplayName(string name)
		{
			if (!Autosave.IsReservedName(name))
				return name;
			try
			{
				var game = Read(name);
				return string.Format(Strings.LoadGame_Autosave, game.Map, game.Day);
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				// InvalidDataException is an IOException.
				_log.LogWarning(e, "The autosave couldn't be read to show its map and day");
				return name;
			}
		}

		/// <summary>Whether there is a saved game with this name, which saving would replace.</summary>
		public bool Exists(string name) => _fileSystem.FileExists(PathFor(name));

		/// <summary>
		/// Saves a game, replacing the one saved under the same name. If saving fails, the
		/// old file stays as it was.
		/// </summary>
		/// <param name="name">The saved game's name, which is also its file name.</param>
		/// <param name="session">The game, which must allow it (see <see cref="GameSession.CanSave"/>).</param>
		/// <param name="terrainTypes">The terrain table from <see cref="GameData.CreateTerrains"/>.</param>
		/// <exception cref="ArgumentException">The name can't be a file name.</exception>
		/// <exception cref="IOException">The file could not be written.</exception>
		public void Save(string name, GameSession session, Terrain[] terrainTypes)
		{
			// The rules for map names suit any file the player names.
			if (!GamePaths.IsValidMapName(name))
				throw new ArgumentException($"\"{name}\" can't be used as a file name.", nameof(name));

			var json = SavedGameJson.Write(SavedGameWriter.Write(session, terrainTypes));
			_fileSystem.CreateDirectory(_directory);
			SafeFileWriter.Write(_fileSystem, PathFor(name), json, _log);
		}

		/// <summary>Loads a saved game, ready to play on.</summary>
		/// <param name="name">The saved game's name.</param>
		/// <param name="terrainTypes">The terrain table from <see cref="GameData.CreateTerrains"/>.</param>
		/// <param name="catalog">The unit types to play with.</param>
		/// <param name="decisions">Where the computer players' decisions come from.</param>
		/// <exception cref="IOException">The file could not be read.</exception>
		/// <exception cref="InvalidDataException">The file isn't a valid saved game, or a newer version of the game wrote it.</exception>
		public GameSession Load(string name, Terrain[] terrainTypes, UnitCatalog catalog, DecisionFactory decisions)
		{
			return SavedGameLoader.Load(Read(name), terrainTypes, catalog, decisions);
		}

		private SavedGame Read(string name) => SavedGameJson.Read(string.Join("\n", _fileSystem.ReadLines(PathFor(name))));

		/// <summary>Deletes a saved game.</summary>
		public void Delete(string name) => _fileSystem.DeleteFile(PathFor(name));
	}
}
