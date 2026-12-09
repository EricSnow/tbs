using Microsoft.Xna.Framework;

namespace TBS.UI
{
	/// <summary>How the game is shown: full screen or not, and the window size.</summary>
	/// <param name="FullScreen">Borderless full screen at the desktop resolution, rather than a window.</param>
	/// <param name="Resolution">The window size, in pixels (kept while full screen, for going back to a window).</param>
	internal readonly record struct DisplaySettings(bool FullScreen, Point Resolution);
}
