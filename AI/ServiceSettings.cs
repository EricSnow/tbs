namespace TBS.AI
{
	/// <summary>
	/// The values <see cref="ServiceDecision"/> works with (#201). <see cref="BuiltIn"/> holds
	/// the values used when there is no settings file or it can't be used.
	/// </summary>
	internal sealed record ServiceSettings
	{
		public static readonly ServiceSettings BuiltIn = new ServiceSettings();

		/// <summary>
		/// A unit with this much life or less, out of 100, goes back to be repaired. 30 is the
		/// requester's choice on #177; 0 sends units back only for ammo.
		/// </summary>
		public int GoBackAtLife { get; init; } = 30;
	}
}
