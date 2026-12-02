namespace TBS.Settings
{
	public class GeneralSettings : SettingsBase
	{
		public bool Fullscreen;
		public int Width;
		public int Height;

		/// <summary>
		/// User interface language as a culture name ("en", "fr"), or empty to
		/// follow the Windows display language.
		/// </summary>
		public string Language;

		/// <summary>Show the frame rate during battles (F3).</summary>
		public bool ShowFps;

		/// <summary>Show debug information (memory, camera, path length) during battles (F4).</summary>
		public bool ShowDebugInfo;

		public GeneralSettings()
		{
			Fullscreen = false;
			Width = 800;
			Height = 480;
			Language = "";
			ShowFps = false;
			ShowDebugInfo = false;
		}
	}
}
