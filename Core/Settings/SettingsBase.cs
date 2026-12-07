using System;

namespace TBS.Core.Settings
{
	/// <summary>
	/// Base for settings files. Each file records the version of its format, so a
	/// file written by an older version of the game can be upgraded when loaded.
	/// </summary>
	[Serializable]
	public abstract class SettingsBase
	{
		/// <summary>
		/// The format version the file was written with. 0 means the file was written
		/// before versions were recorded. Set by <see cref="SettingsManager"/>.
		/// </summary>
		public int Version;

		/// <summary>The format version this build of the game writes.</summary>
		public abstract int CurrentVersion { get; }

		/// <summary>
		/// Converts settings read from an older format. Called once for each loaded
		/// file whose <see cref="Version"/> is older than <see cref="CurrentVersion"/>,
		/// with the version it was written with. Fields missing from older files
		/// already have their defaults.
		/// </summary>
		private protected virtual void UpgradeFrom(int version)
		{
		}

		/// <summary>Brings settings read from a file up to the current format.</summary>
		internal void Upgrade()
		{
			if (Version >= CurrentVersion)
				return;
			UpgradeFrom(Version);
			Version = CurrentVersion;
		}
	}
}
