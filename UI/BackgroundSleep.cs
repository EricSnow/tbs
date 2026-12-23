using System;

namespace TBS.UI
{
	/// <summary>
	/// How long the game sleeps between frames while its window doesn't have focus (#145),
	/// so that a battle left open in the background uses less power.
	/// </summary>
	internal static class BackgroundSleep
	{
		/// <summary>
		/// At most about 10 frames per second. Longer would save little more, and would
		/// make the game feel slow to react when the player switches back.
		/// </summary>
		public static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(100);
	}
}
