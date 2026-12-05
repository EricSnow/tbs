namespace TBS.AI
{
	/// <summary>
	/// Carries out decision responses, the same way for every kind of decision
	/// (template method): responses with nothing to do and responses that can't be
	/// applied any more are reported, the rest are applied. Subclasses say how to
	/// check and apply one kind of response.
	/// </summary>
	public abstract class DecisionHandler<TResponse>
		where TResponse : DecisionResponse
	{
		/// <summary>Carries out a response.</summary>
		/// <returns>Whether it was applied.</returns>
		public bool Handle(TResponse response)
		{
			if (response == null || !response.HasAction)
			{
				OnNothingToDo(response);
				return false;
			}
			if (!CanApply(response))
			{
				OnSkipped(response);
				return false;
			}
			Apply(response);
			OnApplied(response);
			return true;
		}

		/// <summary>Whether the response can still be carried out (the game may have changed since the decision).</summary>
		protected abstract bool CanApply(TResponse response);

		protected abstract void Apply(TResponse response);

		protected virtual void OnApplied(TResponse response)
		{
		}

		protected virtual void OnSkipped(TResponse response)
		{
		}

		protected virtual void OnNothingToDo(TResponse response)
		{
		}
	}
}
