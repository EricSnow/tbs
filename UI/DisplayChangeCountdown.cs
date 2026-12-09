using System;

namespace TBS.UI
{
	/// <summary>
	/// The time left to keep new display settings before they are reverted (#9),
	/// in case the new resolution or mode doesn't show on the player's monitor.
	/// </summary>
	internal sealed class DisplayChangeCountdown
	{
		/// <summary>How long the player has to keep new display settings.</summary>
		public static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(5);

		private TimeSpan _left;

		/// <summary>Starts a countdown of <see cref="DefaultDuration"/>.</summary>
		public DisplayChangeCountdown() : this(DefaultDuration)
		{
		}

		/// <summary>Starts a countdown of <paramref name="duration"/>.</summary>
		public DisplayChangeCountdown(TimeSpan duration)
		{
			if (duration <= TimeSpan.Zero)
				throw new ArgumentOutOfRangeException(nameof(duration), duration, "The countdown must last some time.");
			_left = duration;
		}

		/// <summary>Whole seconds left, rounded up, as shown to the player: 5, 4, … 1, then 0.</summary>
		public int SecondsLeft => (int)Math.Ceiling(_left.TotalSeconds);

		/// <summary>Whether the time has run out.</summary>
		public bool Expired => _left == TimeSpan.Zero;

		/// <summary>Counts down by the time since the last frame.</summary>
		/// <returns>True on the frame the time runs out, so the settings are reverted once.</returns>
		public bool Update(TimeSpan elapsed)
		{
			if (elapsed < TimeSpan.Zero)
				throw new ArgumentOutOfRangeException(nameof(elapsed), elapsed, "Time can't run backwards.");
			if (Expired)
				return false;
			_left = elapsed >= _left ? TimeSpan.Zero : _left - elapsed;
			return Expired;
		}
	}
}
