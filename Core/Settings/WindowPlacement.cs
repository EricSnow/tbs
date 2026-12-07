using System;
using Microsoft.Xna.Framework;

namespace TBS.Core.Settings
{
	/// <summary>
	/// Remembers the game window's size and position, so it reopens where the
	/// player left it.
	/// </summary>
	public static class WindowPlacement
	{
		/// <summary>How far into the window the title bar can be grabbed, for the "still on screen" check.</summary>
		private const int TitleBarGrip = 100;
		private const int TitleBarHeight = 10;

		/// <summary>
		/// Saves the window size and position, unless the game is in full screen
		/// (which always uses the display's size, so the windowed size and position
		/// are kept for later) or the window is minimised (empty size).
		/// </summary>
		/// <returns>Whether the settings changed and were saved.</returns>
		public static bool Remember(SettingsManager settings, bool fullscreen, int width, int height, Point? position)
		{
			if (fullscreen || width <= 0 || height <= 0)
				return false;

			var general = settings.Load<GeneralSettings>();
			var changed = general.Width != width || general.Height != height;
			general.Width = width;
			general.Height = height;
			if (position.HasValue
				&& (!general.HasWindowPosition || general.WindowX != position.Value.X || general.WindowY != position.Value.Y))
			{
				general.HasWindowPosition = true;
				general.WindowX = position.Value.X;
				general.WindowY = position.Value.Y;
				changed = true;
			}

			if (changed)
				settings.Save(general);
			return changed;
		}

		/// <summary>
		/// Where to open the window: the saved position if its title bar is on one
		/// of the monitors, otherwise the saved position moved onto the main display
		/// (for example after a second monitor was unplugged). Null when no position
		/// was saved or the game starts in full screen, leaving it to Windows.
		/// </summary>
		/// <param name="settings">The saved settings, with the window position.</param>
		/// <param name="windowSize">The window's size in pixels.</param>
		/// <param name="mainDisplay">The main display's bounds on the desktop.</param>
		/// <param name="isOnAMonitor">Whether a desktop point is on any connected monitor.</param>
		public static Point? StartPosition(GeneralSettings settings, Point windowSize, Rectangle mainDisplay, Func<Point, bool> isOnAMonitor)
		{
			if (!settings.HasWindowPosition || settings.Fullscreen)
				return null;

			var position = new Point(settings.WindowX, settings.WindowY);
			var grip = new Point(position.X + Math.Min(TitleBarGrip, windowSize.X / 2), position.Y + TitleBarHeight);
			if (isOnAMonitor(grip))
				return position;

			return new Point(
				Math.Max(mainDisplay.Left, Math.Min(position.X, mainDisplay.Right - Math.Min(windowSize.X, mainDisplay.Width))),
				Math.Max(mainDisplay.Top, Math.Min(position.Y, mainDisplay.Bottom - Math.Min(windowSize.Y, mainDisplay.Height))));
		}
	}
}
