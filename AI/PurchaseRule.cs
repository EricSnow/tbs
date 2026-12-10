namespace TBS.AI
{
	/// <summary>One purchase rule: when <paramref name="When"/> holds, buy <paramref name="Priority"/>.</summary>
	/// <param name="When">What must be true for the rule to apply.</param>
	/// <param name="Priority">The kind of unit to buy when it does.</param>
	/// <param name="Reason">Why, in a few words, for the decision's response.</param>
	internal sealed record PurchaseRule(PurchaseCondition When, PurchasePriority Priority, string Reason);
}
