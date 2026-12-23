using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.Xna.Framework;

namespace TBS.UI
{
	[ExcludeFromCodeCoverage(Justification = "Calls Windows.")]
	internal static class NativeMethods
	{
		[StructLayout(LayoutKind.Sequential)]
		private struct NativePoint
		{
			public int X;
			public int Y;
		}

		private const uint MonitorDefaultToNull = 0;

		[DllImport("user32.dll")]
		private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);

		private const uint MessageBoxIconError = 0x10;

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern int MessageBoxW(IntPtr owner, string text, string caption, uint type);

		/// <summary>
		/// Shows an error in a Windows message box and waits for the player to close it.
		/// Used when the game crashes, so it needs no window or graphics.
		/// </summary>
		public static void ShowError(string title, string text)
		{
			MessageBoxW(IntPtr.Zero, text, title, MessageBoxIconError);
		}

		/// <summary>Shows a folder in Windows Explorer.</summary>
		/// <exception cref="System.ComponentModel.Win32Exception">Windows can't open it.</exception>
		public static void OpenFolder(string path)
		{
			using (Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }))
			{
			}
		}

		/// <summary>Whether a desktop point is on any connected monitor; false, logged to <paramref name="log"/>, if Windows can't tell.</summary>
		public static bool IsOnAMonitor(Point point, ILogger log)
		{
			try
			{
				return MonitorFromPoint(new NativePoint { X = point.X, Y = point.Y }, MonitorDefaultToNull) != IntPtr.Zero;
			}
			catch (Exception e)
			{
				log.LogWarning(e, "Couldn't check whether {Point} is on a monitor, so the window opens at the default position", point);
				return false;
			}
		}
	}
}
