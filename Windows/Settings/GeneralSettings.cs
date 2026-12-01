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

		public GeneralSettings()
		{
			Fullscreen = false;
			Width = 800;
			Height = 480;
			Language = "";
		}
	}
}
