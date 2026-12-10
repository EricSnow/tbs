using System;
using System.Collections.Generic;
using System.IO;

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
		private readonly List<string> _problems = new List<string>();

		/// <summary>A factory with the decisions built into the game.</summary>
		public static DecisionFactory CreateDefault()
		{
			var factory = new DecisionFactory();
			factory.Register<PurchaseRequest, PurchaseResponse>(PurchaseDecision.DecisionName, () => new PurchaseDecision());
			return factory;
		}

		/// <summary>
		/// A factory whose decisions follow the rules in data files where there are
		/// some (#31), and the built-in rules otherwise. A file that can't be read or
		/// holds invalid rules is reported in <see cref="Problems"/>, and the built-in
		/// rules are used instead, so a bad file never stops the game.
		/// </summary>
		/// <param name="readRules">
		/// Gives the text of a decision's rules file from the decision's name (such as
		/// <see cref="PurchaseDecision.DecisionName"/>), or null when it has none. It
		/// may throw <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/>.
		/// </param>
		public static DecisionFactory CreateFromFiles(Func<string, string> readRules)
		{
			if (readRules == null)
				throw new ArgumentNullException(nameof(readRules));

			var factory = CreateDefault();
			var name = PurchaseDecision.DecisionName;
			try
			{
				var text = readRules(name);
				if (text != null)
				{
					var rules = PurchaseRulesReader.Parse(text);
					factory.Register<PurchaseRequest, PurchaseResponse>(name, () => new PurchaseDecision(rules));
				}
			}
			catch (Exception ex) when (ex is InvalidDataException || ex is IOException || ex is UnauthorizedAccessException)
			{
				factory._problems.Add(name + ": " + ex.Message + " The built-in rules are used instead.");
			}
			return factory;
		}

		/// <summary>
		/// Why rules files couldn't be used, one message per decision, each starting
		/// with the decision's name. Empty when every file was fine (or there were none).
		/// </summary>
		public IReadOnlyList<string> Problems => _problems;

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
