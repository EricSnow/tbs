using System.Collections.Generic;

namespace TBS.Core.Session
{
	/// <summary>
	/// A context menu the game wants to show: what it is for, and the entries in it.
	/// </summary>
	public sealed class ContextMenuRequest
	{
		internal ContextMenuRequest(string context, IReadOnlyList<string> actions, IReadOnlyDictionary<string, int> prices = null)
		{
			Context = context;
			Actions = actions;
			Prices = prices;
		}

		/// <summary>One of the GameSession.Context* constants.</summary>
		public string Context { get; }

		/// <summary>Entry IDs: GameSession.Action* constants, or unit types in a build menu.</summary>
		public IReadOnlyList<string> Actions { get; }

		/// <summary>For a build menu, the price of each unit type; otherwise null.</summary>
		public IReadOnlyDictionary<string, int> Prices { get; }
	}
}
