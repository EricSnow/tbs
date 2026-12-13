namespace TBS.AI
{
	/// <summary>What kind of unit the AI wants to buy.</summary>
	internal enum PurchasePriority
	{
		None,
		Any,
		Land,
		Sea,
		Air,
		/// <summary>A unit that can capture buildings (#50).</summary>
		Capture,
	}
}
