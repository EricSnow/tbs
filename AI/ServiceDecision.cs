using System;

namespace TBS.AI
{
	/// <summary>
	/// Decides whether an AI unit goes back to a building that repairs and resupplies it
	/// (#201): one out of ammo, or with <see cref="ServiceSettings.GoBackAtLife"/> life or
	/// less, is of little use at the front, and would only block the way of others (#177).
	/// </summary>
	public sealed class ServiceDecision : IDecision<ServiceRequest, ServiceResponse>
	{
		/// <summary>The name this decision is registered under in <see cref="DecisionFactory"/>.</summary>
		public const string DecisionName = "Service";

		/// <summary>A service decision with the built-in settings.</summary>
		public ServiceDecision()
			: this(ServiceSettings.BuiltIn)
		{
		}

		/// <param name="settings">The numbers the rule uses.</param>
		internal ServiceDecision(ServiceSettings settings)
		{
			Settings = settings ?? throw new ArgumentNullException(nameof(settings));
		}

		internal ServiceSettings Settings { get; }

		/// <inheritdoc/>
		public string Name => DecisionName;

		/// <inheritdoc/>
		public ServiceResponse Decide(ServiceRequest request)
		{
			if (request == null)
				throw new ArgumentNullException(nameof(request));
			if (request.OutOfAmmo)
				return ServiceResponse.Back("out of ammo");
			if (request.Life <= Settings.GoBackAtLife)
				return ServiceResponse.Back("badly damaged");
			return ServiceResponse.Stay("fit to fight");
		}
	}
}
