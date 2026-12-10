namespace TBS.Core.Settings
{
	/// <summary>How the AI players' turns are shown (#22).</summary>
	public enum AISpeed
	{
		/// <summary>All at once: the map just changes.</summary>
		Instant,
		/// <summary>Unit by unit, quickly.</summary>
		Fast,
		/// <summary>Unit by unit, at the pace of the player's own moves.</summary>
		Normal,
	}
}
