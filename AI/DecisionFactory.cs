using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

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
		private readonly ILoggerFactory _logging;

		/// <summary>An empty factory; the game uses <see cref="CreateDefault"/> or <see cref="CreateFromFiles"/>.</summary>
		/// <param name="logging">Where the decisions log what they decide, or null for no logging.</param>
		internal DecisionFactory(ILoggerFactory logging = null)
		{
			_logging = logging ?? NullLoggerFactory.Instance;
		}

		/// <summary>A factory with the decisions built into the game.</summary>
		/// <param name="logging">
		/// Where the decisions log what they decide (at <see cref="LogLevel.Debug"/>, #88),
		/// or null for no logging.
		/// </param>
		public static DecisionFactory CreateDefault(ILoggerFactory logging = null)
		{
			var factory = new DecisionFactory(logging);
			factory.RegisterPurchase(PurchaseSettings.BuiltIn);
			factory.RegisterAttack(AttackSettings.BuiltIn);
			factory.RegisterService(ServiceSettings.BuiltIn);
			return factory;
		}

		/// <summary>
		/// A factory whose decisions use the settings in data files where there are
		/// some (#31), and the built-in settings otherwise. A file that can't be read
		/// or holds invalid settings is reported in <see cref="Problems"/>, and the
		/// built-in settings are used instead, so a bad file never stops the game.
		/// </summary>
		/// <param name="readSettings">
		/// Gives the text of a decision's settings file from the decision's name (such
		/// as <see cref="PurchaseDecision.DecisionName"/>, <see cref="AttackDecision.DecisionName"/> or <see cref="ServiceDecision.DecisionName"/>), or null when it has none. It
		/// may throw <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/>.
		/// </param>
		/// <param name="logging">
		/// Where the decisions log what they decide (at <see cref="LogLevel.Debug"/>, #88),
		/// or null for no logging.
		/// </param>
		public static DecisionFactory CreateFromFiles(Func<string, string> readSettings, ILoggerFactory logging = null)
		{
			if (readSettings == null)
				throw new ArgumentNullException(nameof(readSettings));

			var factory = CreateDefault(logging);
			factory.ReadSettings(readSettings, PurchaseDecision.DecisionName, text => factory.RegisterPurchase(PurchaseSettingsReader.Parse(text)));
			factory.ReadSettings(readSettings, AttackDecision.DecisionName, text => factory.RegisterAttack(AttackSettingsReader.Parse(text)));
			factory.ReadSettings(readSettings, ServiceDecision.DecisionName, text => factory.RegisterService(ServiceSettingsReader.Parse(text)));
			return factory;
		}

		/// <summary>
		/// Registers a decision with the settings in its file, if it has one; a file that can't
		/// be used goes in <see cref="Problems"/> and the built-in settings stay.
		/// </summary>
		private void ReadSettings(Func<string, string> readSettings, string name, Action<string> register)
		{
			try
			{
				var text = readSettings(name);
				if (text != null)
					register(text);
			}
			catch (Exception ex) when (ex is InvalidDataException || ex is IOException || ex is UnauthorizedAccessException)
			{
				_problems.Add(name + ": " + ex.Message + " The built-in settings are used instead.");
			}
		}

		/// <summary>
		/// Why settings files couldn't be used, one message per decision, each starting
		/// with the decision's name. Empty when every file was fine (or there were none).
		/// </summary>
		public IReadOnlyList<string> Problems => _problems;

		/// <summary>Registers (or replaces) the purchase decision, with these settings and the factory's logging.</summary>
		private void RegisterPurchase(PurchaseSettings settings)
		{
			var log = _logging.CreateLogger<PurchaseDecision>();
			Register<PurchaseRequest, PurchaseResponse>(PurchaseDecision.DecisionName, () => new PurchaseDecision(settings, log));
		}

		/// <summary>Registers (or replaces) the attack decision (#176), with these settings.</summary>
		private void RegisterAttack(AttackSettings settings) =>
			Register<AttackRequest, AttackResponse>(AttackDecision.DecisionName, () => new AttackDecision(settings));

		/// <summary>Registers (or replaces) the decision to go back for repairs and ammo (#201), with these settings.</summary>
		private void RegisterService(ServiceSettings settings) =>
			Register<ServiceRequest, ServiceResponse>(ServiceDecision.DecisionName, () => new ServiceDecision(settings));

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
