namespace TBS.UI
{
	/// <summary>Stepping through a range of values that wraps around, as menu entries do.</summary>
	internal static class Cycle
	{
		/// <summary>
		/// <paramref name="value"/> moved by <paramref name="step"/> within
		/// <paramref name="min"/>..<paramref name="max"/>, wrapping at both ends.
		/// </summary>
		public static int Step(int value, int step, int min, int max)
		{
			var count = max - min + 1;
			return ((value - min + step) % count + count) % count + min;
		}
	}
}
