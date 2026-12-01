using System;
using System.IO;
using TBS.IO;

namespace TBS.Settings
{
	/// <summary>
	/// Loads and saves settings objects as XML files, one file per settings type.
	/// </summary>
	class SettingsManager
	{
		const string Extension = ".xml";

		private readonly IFileSystem _fileSystem;

		public string Directory { get; protected set; }

		/// <summary>
		/// Settings in the game's settings folder on disk.
		/// </summary>
		public SettingsManager()
			: this(PhysicalFileSystem.Instance, GamePaths.SettingsDirectory)
		{
		}

		public SettingsManager(IFileSystem fileSystem, string directory)
		{
			_fileSystem = fileSystem;
			Directory = directory;
		}

		/// <summary>
		/// Load a settings file
		/// </summary>
		public T Load<T>()
		{
			var t = typeof(T);
			return Load<T>(t.Name);
		}

		/// <summary>
		/// Load a settings file, or return default settings if it is missing or unreadable.
		/// </summary>
		public T Load<T>(string name)
		{
			try
			{
				using (var stream = _fileSystem.OpenRead(PathFor(name)))
					return Serializer.Read<T>(stream);
			}
			catch (Exception)
			{
				var t = typeof(T);
				return (T)Activator.CreateInstance(t);
			}
		}

		public void Save<T>(T o)
		{
			var t = typeof(T);
			Save(o, t.Name);
		}

		/// <summary>
		/// Save a settings file, creating the settings folder if needed.
		/// </summary>
		public void Save<T>(T o, string name)
		{
			_fileSystem.CreateDirectory(Directory);
			using (var stream = _fileSystem.Create(PathFor(name)))
				Serializer.Write(o, stream);
		}

		private string PathFor(string name)
		{
			return Path.Combine(Directory, name + Extension);
		}
	}
}
