using System;
using System.IO;

namespace TBS.Settings
{
	public class SettingsManager
	{
		const string Extension = ".xml";
		public string Directory { get; protected set; }

		public SettingsManager()
			: this(GamePaths.SettingsDirectory)
		{
		}

		public SettingsManager(string directory)
		{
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
				return Serializer.Read<T>(PathFor(name));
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

		public void Save<T>(T o, string name)
		{
			Serializer.Write(o, PathFor(name));
		}

		private string PathFor(string name)
		{
			return Path.Combine(Directory, name + Extension);
		}
	}
}
