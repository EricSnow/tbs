using System.Collections.Generic;
using TBS.Core.Localization;

namespace TBS.Core.Settings
{
	/// <summary>
	/// The options the player chooses, saved in <c>%LOCALAPPDATA%\TBS\settings.xml</c>.
	/// </summary>
	/// <remarks>
	/// Version history:
	/// <list type="bullet">
	/// <item>0: no version recorded (kept in the game's install folder).</item>
	/// <item>1: version recorded; window position added.</item>
	/// <item>2: AI speed added (Normal in older files).</item>
	/// <item>3: skin added (the game's own art in older files).</item>
	/// <item>4: key bindings added (the default keys in older files).</item>
	/// </list>
	/// When changing the format, raise <see cref="CurrentVersion"/> and convert
	/// older files in <see cref="SettingsBase.UpgradeFrom"/>.
	/// </remarks>
	[SettingsFile("settings")]
	public class GeneralSettings : SettingsBase
	{
		/// <summary>Window width, in pixels, before the player picks one.</summary>
		public const int DefaultWidth = 800;
		/// <summary>Window height, in pixels, before the player picks one.</summary>
		public const int DefaultHeight = 480;

		/// <inheritdoc/>
		public override int CurrentVersion => 4;

		/// <summary>Whether the game runs full screen.</summary>
		public bool Fullscreen;
		/// <summary>Window or screen width in pixels.</summary>
		public int Width;
		/// <summary>Window or screen height in pixels.</summary>
		public int Height;

		/// <summary>
		/// User interface language as a culture name ("en", "fr", "es"), or empty to
		/// follow the Windows display language.
		/// </summary>
		public string Language;

		/// <summary>Show the frame rate during battles (F3).</summary>
		public bool ShowFps;

		/// <summary>Show debug information (memory, camera, path length) during battles (F4).</summary>
		public bool ShowDebugInfo;

		/// <summary>Whether <see cref="WindowX"/> and <see cref="WindowY"/> hold a saved window position.</summary>
		public bool HasWindowPosition;

		/// <summary>The window's top-left corner on the desktop, when <see cref="HasWindowPosition"/>.</summary>
		public int WindowX;
		/// <summary>The window's top edge; see <see cref="WindowX"/>.</summary>
		public int WindowY;

		/// <summary>How the AI players' turns are shown (#22).</summary>
		public AISpeed AISpeed;

		/// <summary>The name of the skin the game is drawn with (#139), or empty for the game's own art.</summary>
		public string Skin;

		/// <summary>
		/// The keyboard shortcuts the player chose (#194), by command. A command that isn't
		/// listed, or whose key can't be read, uses its default key.
		/// </summary>
		public List<KeyBindingSetting> KeyBindings;

		/// <summary>Creates the default settings.</summary>
		public GeneralSettings()
		{
			Fullscreen = false;
			Width = DefaultWidth;
			Height = DefaultHeight;
			Language = "";
			ShowFps = false;
			ShowDebugInfo = false;
			HasWindowPosition = false;
			AISpeed = AISpeed.Normal;
			Skin = "";
			KeyBindings = new List<KeyBindingSetting>();
		}
	}
}
