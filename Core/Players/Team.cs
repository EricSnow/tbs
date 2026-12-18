namespace TBS.Core.Players
{
	/// <summary>
	/// The team a player is on (#127): players on the same team are allies. Names shown to
	/// players come from <see cref="Localization.DisplayNames"/>.
	/// </summary>
	public enum Team
	{
		/// <summary>On their own, against everyone else, like the others with no team.</summary>
		None,

		/// <summary>The Eagles.</summary>
		Eagles,

		/// <summary>The Cobras.</summary>
		Cobras,

		/// <summary>The Wolves.</summary>
		Wolves,

		/// <summary>The Bears.</summary>
		Bears,
	}
}
