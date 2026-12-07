namespace TBS.AI
{
	/// <summary>
	/// One AI decision: takes a request describing the situation and returns a
	/// response saying what to do. Decisions don't change anything themselves; a
	/// <see cref="DecisionHandler{TResponse}"/> carries the response out. This keeps
	/// the rules free of game types, so they are easy to test and to replace.
	/// </summary>
	/// <typeparam name="TRequest">Everything the decision needs to know.</typeparam>
	/// <typeparam name="TResponse">What was decided.</typeparam>
	public interface IDecision<in TRequest, out TResponse>
		where TResponse : DecisionResponse
	{
		/// <summary>The name the decision is registered under in a <see cref="DecisionFactory"/>.</summary>
		string Name { get; }

		/// <summary>Decides what to do for a request.</summary>
		TResponse Decide(TRequest request);
	}
}
