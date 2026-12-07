using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace TBS.UI
{
	/// <summary>
	/// The window sizes offered in the Options screen.
	/// </summary>
	internal static class DisplayResolutions
	{
		/// <summary>
		/// Common window sizes, smallest first.
		/// </summary>
		public static readonly IReadOnlyList<Point> Common = new[]
		{
			new Point(640, 480),
			new Point(800, 480),
			new Point(800, 600),
			new Point(854, 480),
			new Point(1024, 600),
			new Point(1024, 768),
			new Point(1152, 768),
			new Point(1280, 720),
			new Point(1280, 768),
			new Point(1280, 800),
			new Point(1280, 854),
			new Point(1280, 960),
			new Point(1280, 1024),
			new Point(1366, 768),
			new Point(1400, 1050),
			new Point(1440, 900),
			new Point(1440, 960),
			new Point(1600, 1200),
			new Point(1680, 1050),
			new Point(1920, 1080),
			new Point(1920, 1200),
			new Point(2048, 1080),
			new Point(2048, 1536),
			new Point(2560, 1440),
			new Point(2560, 1600),
			new Point(2560, 2048),
			new Point(3840, 2160)
		};

		/// <summary>
		/// Window sizes for a display: the common sizes that fit on it and share its
		/// aspect ratio, plus 800x600, plus the saved size so that opening and leaving
		/// the Options screen never changes the resolution. Sorted by width, then height.
		/// </summary>
		public static List<Point> ForDisplay(int displayWidth, int displayHeight, Point saved)
		{
			var ratio = (float)displayWidth / displayHeight;
			var resolutions = Common
				.Where(res => Math.Abs((float)res.X / res.Y - ratio) < 0.001f && res.X <= displayWidth && res.Y <= displayHeight
					|| res.X == 800 && res.Y == 600)
				.ToList();

			if (!resolutions.Contains(saved))
			{
				resolutions.Add(saved);
				resolutions.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
			}
			return resolutions;
		}
	}
}
