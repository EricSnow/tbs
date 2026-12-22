using System;
using System.IO;
using System.Linq;
using TBS.Core;
using TBS.Core.IO;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// The player's skins (#139): folders that hold the pictures they replace, under the
	/// same paths as the game's own.
	/// </summary>
	internal sealed class SkinStore
	{
		/// <summary>The "name" of the game's own art, as it is kept in the settings.</summary>
		public const string Default = "";

		private readonly IFileSystem _fileSystem;
		private readonly string _artDirectory;

		/// <param name="fileSystem">The disk.</param>
		/// <param name="directory">The folder with a folder for each skin. It doesn't have to exist.</param>
		/// <param name="artDirectory">The folder with the game's own pictures.</param>
		public SkinStore(IFileSystem fileSystem, string directory, string artDirectory)
		{
			_fileSystem = fileSystem;
			Directory = directory;
			_artDirectory = artDirectory;
		}

		/// <summary>The folder the skins are in.</summary>
		public string Directory { get; }

		/// <summary>The names of the skins, sorted. Folders whose name a skin can't have are left out.</summary>
		public string[] GetNames()
		{
			if (!_fileSystem.DirectoryExists(Directory))
				return Array.Empty<string>();
			return _fileSystem.GetDirectories(Directory)
				.Select(Path.GetFileName)
				.Where(IsValidName)
				.OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
				.ToArray();
		}

		/// <summary>Whether a skin can have this name. The rules for map names suit any name the player types for a file or folder.</summary>
		public static bool IsValidName(string name) => GamePaths.IsValidMapName(name);

		/// <summary>Whether the player has a skin with this name.</summary>
		public bool Exists(string name) => IsValidName(name) && _fileSystem.DirectoryExists(PathFor(name));

		/// <summary>The files of a skin.</summary>
		public SkinResolver Open(string name) => new SkinResolver(_fileSystem, PathFor(name));

		/// <summary>
		/// The skin after (step 1) or before (step -1) another, going round: the game's own
		/// art (<see cref="Default"/>), then every skin. Goes on from <see cref="Default"/>
		/// when the skin is gone.
		/// </summary>
		public string Next(string name, int step)
		{
			var names = GetNames().Prepend(Default).ToArray();
			var current = Math.Max(0, Array.FindIndex(names, n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)));
			return names[Cycle.Step(current, step, 0, names.Length - 1)];
		}

		/// <summary>Creates the folder for skins, unless it exists.</summary>
		public void CreateDirectory() => _fileSystem.CreateDirectory(Directory);

		/// <summary>
		/// Makes a new skin with a copy of every picture the game draws, ready to change.
		/// If a picture can't be copied, the skin keeps those copied before it: it works,
		/// because the game's own art fills in the rest.
		/// </summary>
		/// <exception cref="ArgumentException">A skin can't have this name.</exception>
		/// <exception cref="IOException">There already is a skin with this name, or a picture couldn't be copied.</exception>
		/// <exception cref="UnauthorizedAccessException">Windows doesn't allow writing there.</exception>
		public void CreateFromDefault(string name, ArtManifest art)
		{
			if (!IsValidName(name))
				throw new ArgumentException($"\"{name}\" can't be a skin's name.", nameof(name));
			if (Exists(name))
				throw new IOException($"There already is a skin called \"{name}\".");

			foreach (var picture in art.Pictures)
			{
				var file = picture.FileName.Replace('/', Path.DirectorySeparatorChar);
				var copy = Path.Combine(PathFor(name), file);
				_fileSystem.CreateDirectory(Path.GetDirectoryName(copy));
				Copy(Path.Combine(_artDirectory, file), copy);
			}
		}

		private void Copy(string source, string destination)
		{
			using (var original = _fileSystem.OpenRead(source))
			using (var copy = _fileSystem.Create(destination))
				original.CopyTo(copy);
		}

		private string PathFor(string name) => Path.Combine(Directory, name);
	}
}
