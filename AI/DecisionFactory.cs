using System;
using System.Collections.Generic;

namespace TBS.AI
{
	/// <summary>
	/// Creates decisions by name, so callers depend only on
	/// <see cref="IDecision{TRequest, TResponse}"/> and the rules behind a name can
	/// be changed (for example loaded from a file, #31) without touching callers.
	/// </summary>
	public sealed class DecisionFactory
	{
		private readonly Dictionary<string, Func<object>> _creators = new Dictionary<string, Func<object>>(StringComparer.Ordinal);

		/// <summary>A factory with the decisions built into the game.</summary>
		public static DecisionFactory CreateDefault()
		{
			var factory = new DecisionFactory();
			factory.Register<PurchaseRequest, PurchaseResponse>(PurchaseDecision.DecisionName, () => new PurchaseDecision());
			return factory;
		}

		/// <summary>Registers (or replaces) how a decision is created.</summary>
		internal void Register<TRequest, TResponse>(string name, Func<IDecision<TRequest, TResponse>> create)
			where TResponse : DecisionResponse
		{
			if (string.IsNullOrEmpty(name))
				throw new ArgumentException("A decision needs a name.", nameof(name));
			if (create == null)
				throw new ArgumentNullException(nameof(create));
			_creators[name] = create;
		}

		/// <summary>Whether a decision is registered under this name.</summary>
		public bool Contains(string name) => name != null && _creators.ContainsKey(name);

		/// <summary>Creates the decision registered under a name.</summary>
		/// <exception cref="KeyNotFoundException">No decision has that name.</exception>
		/// <exception cref="InvalidOperationException">The decision takes or returns other types.</exception>
		public IDecision<TRequest, TResponse> Create<TRequest, TResponse>(string name)
			where TResponse : DecisionResponse
		{
			if (!Contains(name))
				throw new KeyNotFoundException("No decision is registered as \"" + name + "\".");
			if (_creators[name]() is IDecision<TRequest, TResponse> decision)
				return decision;
			throw new InvalidOperationException(
				"The decision \"" + name + "\" doesn't take " + typeof(TRequest).Name + " and return " + typeof(TResponse).Name + ".");
		}
	}
}
