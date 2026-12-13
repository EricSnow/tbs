namespace TBS.AI
{
	/// <summary>A grouping that wants units this turn, how many, and why (#97).</summary>
	internal sealed record PurchasePlanStep(PurchaseGrouping Grouping, int Wanted, string Why);
}
