namespace TBS.AI
{
	/// <summary>What <see cref="ServiceDecision"/> decided: whether the unit goes back to be repaired and resupplied.</summary>
	public sealed class ServiceResponse : DecisionResponse
	{
		private ServiceResponse(bool goBack, string reason)
			: base(goBack, reason)
		{
		}

		/// <summary>Whether the unit goes back to a building that services it, rather than fight on.</summary>
		public bool GoBack => HasAction;

		internal static ServiceResponse Back(string reason) => new ServiceResponse(true, reason);

		internal static ServiceResponse Stay(string reason) => new ServiceResponse(false, reason);
	}
}
