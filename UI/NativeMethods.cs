using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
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

		/// <summary>Whether a desktop point is on any connected monitor.</summary>
		public static bool IsOnAMonitor(Point point)
		{
			try
			{
				return MonitorFromPoint(new NativePoint { X = point.X, Y = point.Y }, MonitorDefaultToNull) != IntPtr.Zero;
			}
			catch (Exception)
			{
				return false;
			}
		}
	}
}
