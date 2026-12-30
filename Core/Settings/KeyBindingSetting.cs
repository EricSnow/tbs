namespace TBS.Core.Settings
{
	/// <summary>
	/// One keyboard shortcut the player changed (#194), as saved in the settings file.
	/// Stored as text because the game rules don't use MonoGame's input types; the
	/// game's window reads and writes it.
	/// </summary>
	public class KeyBindingSetting
	{
		/// <summary>The command's name, for example "NextUnit".</summary>
		public string Command;

		/// <summary>The key with its modifiers, for example "Shift+Tab".</summary>
		public string Key;
	}
}
