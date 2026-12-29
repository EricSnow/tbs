using System;

namespace TBS.UI
{
	/// <summary>
	/// Which of the two arrows beside a menu entry shows as pressed (#223): the one just
	/// clicked, or the one of the key just pressed, for a moment.
	/// </summary>
	internal sealed class ArrowFlash
	{
		/// <summary>How long an arrow shows as pressed: long enough to notice, short enough to see each of several quick presses.</summary>
		public static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(150);

		private int _step;
		private TimeSpan _left;

		/// <summary>Shows an arrow as pressed, and the other one as not.</summary>
		/// <param name="step">Less than 0 for the left arrow, more for the right one.</param>
		public void Press(int step)
		{
			_step = Math.Sign(step);
			_left = Duration;
		}

		/// <summary>Lets time go by.</summary>
		public void Update(TimeSpan elapsed)
		{
			if (_left > TimeSpan.Zero)
				_left -= elapsed;
		}

		/// <summary>Whether an arrow shows as pressed now.</summary>
		/// <param name="step">Less than 0 for the left arrow, more for the right one.</param>
		public bool IsPressed(int step) => _left > TimeSpan.Zero && Math.Sign(step) == _step;
	}
}
