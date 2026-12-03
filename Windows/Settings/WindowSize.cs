namespace TBS.Settings
{
	/// <summary>
	/// Remembers the size of the game window, so it opens at the same size next time.
	/// </summary>
	internal static class WindowSize
	{
		/// <summary>
		/// Saves the window size, unless the game is in full screen (which always
		/// uses the display's size) or the size is empty (a minimised window).
		/// </summary>
		/// <returns>Whether the settings were saved.</returns>
		public static bool Remember(SettingsManager settings, bool fullscreen, int width, int height)
		{
			if (fullscreen || width <= 0 || height <= 0)
				return false;

			var general = settings.Load<GeneralSettings>();
			if (general.Width == width && general.Height == height)
				return false;

			general.Width = width;
			general.Height = height;
			settings.Save(general);
			return true;
		}
	}
}
