using System;
using System.IO;
using System.Reflection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using TBS.Core.IO;

namespace TBS.Core.Settings
{
	/// <summary>
	/// Loads and saves settings objects as XML files, one file per settings type,
	/// in the user's own settings folder.
	/// </summary>
	/// <remarks>
	/// <list type="bullet">
	/// <item>Files are named by <see cref="SettingsFileAttribute"/>, or by the type name.</item>
	/// <item>A file missing from the settings folder is copied from the legacy folder
	/// (the game's install folder, where older versions kept settings) the first
	/// time it is loaded.</item>
	/// <item>Saving writes a temporary file and then replaces the old one, so a
	/// failed save never leaves a half-written file.</item>
	/// <item>A file that can't be read is kept as <c>*.corrupt</c> and defaults are used.</item>
	/// <item>Problems that don't stop the game, such as using defaults, are logged as warnings (#88).</item>
	/// <item>Settings deriving from <see cref="SettingsBase"/> are upgraded to the current version when loaded.</item>
	/// </list>
	/// </remarks>
	public class SettingsManager
	{
		const string Extension = ".xml";
		const string TemporaryExtension = ".tmp";
		const string CorruptExtension = ".corrupt";

		private readonly IFileSystem _fileSystem;
		private readonly ILogger<SettingsManager> _log;

		internal string Directory { get; private set; }

		/// <summary>Where older versions of the game kept settings, or null.</summary>
		internal string LegacyDirectory { get; }

		/// <summary>
		/// Settings in the user's settings folder on disk, migrating any from the
		/// game's install folder.
		/// </summary>
		public SettingsManager()
			: this(NullLogger<SettingsManager>.Instance)
		{
		}

		/// <summary>
		/// Settings in the user's settings folder on disk, migrating any from the
		/// game's install folder, and logging problems to <paramref name="log"/>.
		/// </summary>
		public SettingsManager(ILogger<SettingsManager> log)
			: this(PhysicalFileSystem.Instance, GamePaths.SettingsDirectory, GamePaths.LegacySettingsDirectory, log)
		{
		}

		internal SettingsManager(IFileSystem fileSystem, string directory, string legacyDirectory = null, ILogger<SettingsManager> log = null)
		{
			_fileSystem = fileSystem;
			_log = log ?? NullLogger<SettingsManager>.Instance;
			Directory = directory;
			LegacyDirectory = legacyDirectory;
		}

		/// <summary>The file name (without extension) used for a settings type.</summary>
		internal static string FileNameFor(Type type) =>
			type.GetCustomAttribute<SettingsFileAttribute>()?.Name ?? type.Name;

		/// <summary>
		/// Load a settings file
		/// </summary>
		public T Load<T>()
		{
			return Load<T>(FileNameFor(typeof(T)));
		}

		/// <summary>
		/// Load a settings file, or return default settings if it is missing or unreadable.
		/// </summary>
		public T Load<T>(string name)
		{
			var path = PathFor(name);
			Stream stream;
			try
			{
				stream = _fileSystem.OpenRead(path);
			}
			catch (Exception e) when (e is FileNotFoundException || e is DirectoryNotFoundException)
			{
				return TryMigrateLegacy(name, out T migrated) ? migrated : Defaults<T>();
			}
			catch (Exception e)
			{
				// Unreachable (permissions, locked...): use defaults, but leave the file alone.
				_log.LogWarning(e, "The settings file {Path} couldn't be opened, so the default settings are used", path);
				return Defaults<T>();
			}

			T settings;
			try
			{
				using (stream)
					settings = Serializer.Read<T>(stream);
			}
			catch (Exception e)
			{
				_log.LogWarning(e, "The settings file {Path} couldn't be read, so it is kept as {Extension} and the default settings are used", path, CorruptExtension);
				KeepCorruptFile(path);
				return Defaults<T>();
			}
			return UpToDate(settings);
		}

		/// <summary>
		/// Copies a settings file from the legacy folder into the settings folder.
		/// Returns false when there is nothing (readable) to migrate.
		/// </summary>
		private bool TryMigrateLegacy<T>(string name, out T settings)
		{
			settings = default;
			if (LegacyDirectory == null)
				return false;
			var legacyPath = Path.Combine(LegacyDirectory, typeof(T).Name + Extension);
			if (!_fileSystem.FileExists(legacyPath))
				return false;

			try
			{
				using (var stream = _fileSystem.OpenRead(legacyPath))
					settings = UpToDate(Serializer.Read<T>(stream));
			}
			catch (Exception e)
			{
				_log.LogWarning(e, "The old settings file {Path} couldn't be read, so it isn't copied", legacyPath);
				settings = default;
				return false;
			}

			// Best effort: if the copy can't be written, it is tried again next time.
			TrySave(settings, name, out _);
			return true;
		}

		private static T Defaults<T>()
		{
			var settings = (T)Activator.CreateInstance(typeof(T));
			if (settings is SettingsBase versioned)
				versioned.Version = versioned.CurrentVersion;
			return settings;
		}

		private static T UpToDate<T>(T settings)
		{
			(settings as SettingsBase)?.Upgrade();
			return settings;
		}

		private void KeepCorruptFile(string path)
		{
			try
			{
				_fileSystem.MoveFile(path, path + CorruptExtension, true);
			}
			catch (Exception e)
			{
				// Keeping a copy is a courtesy; defaults are used either way.
				_log.LogWarning(e, "The unreadable settings file {Path} couldn't be kept", path);
			}
		}

		/// <summary>Saves a settings file under its type's file name. See <see cref="Save{T}(T, string)"/>.</summary>
		public void Save<T>(T o)
		{
			Save(o, FileNameFor(typeof(T)));
		}

		/// <summary>
		/// Save a settings file, creating the settings folder if needed. The file is
		/// written next to the old one first and then replaces it.
		/// </summary>
		public void Save<T>(T o, string name)
		{
			if (o is SettingsBase versioned)
				versioned.Version = versioned.CurrentVersion;

			var path = PathFor(name);
			var temporary = path + TemporaryExtension;
			_fileSystem.CreateDirectory(Directory);
			try
			{
				using (var stream = _fileSystem.Create(temporary))
					Serializer.Write(o, stream);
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
					_log.LogWarning(e, "The temporary settings file {Path} couldn't be deleted", temporary);
				}
				throw;
			}
		}

		/// <summary>Saves a settings file under its type's file name. See <see cref="TrySave{T}(T, string, out string)"/>.</summary>
		public bool TrySave<T>(T o, out string error)
		{
			return TrySave(o, FileNameFor(typeof(T)), out error);
		}

		/// <summary>
		/// Saves a settings file, returning false and a reason the user can be shown
		/// when it can't be saved.
		/// </summary>
		public bool TrySave<T>(T o, string name, out string error)
		{
			try
			{
				Save(o, name);
				error = null;
				return true;
			}
			catch (Exception e)
			{
				_log.LogWarning(e, "The settings file {Name} couldn't be saved", name);
				error = e.Message;
				return false;
			}
		}

		private string PathFor(string name)
		{
			return Path.Combine(Directory, name + Extension);
		}
	}
}
