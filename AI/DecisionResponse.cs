namespace TBS.AI
{
	/// <summary>
	/// The common part of every decision's response, so handlers and logs treat
	/// all decisions the same way.
	/// </summary>
	public abstract class DecisionResponse
	{
		private protected DecisionResponse(bool hasAction, string reason)
		{
			HasAction = hasAction;
			Reason = reason ?? string.Empty;
		}

		/// <summary>Whether there is something to do; false means "do nothing".</summary>
		internal bool HasAction { get; }

		/// <summary>Why the decision was made, for debugging and logs (not shown to players).</summary>
		internal string Reason { get; }
	}
}
