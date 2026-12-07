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

		/// <summary>Carries out a response that <see cref="CanApply"/> accepted.</summary>
		protected abstract void Apply(TResponse response);

		/// <summary>Called after a response was applied. Does nothing by default.</summary>
		protected virtual void OnApplied(TResponse response)
		{
		}

		/// <summary>Called when a response can no longer be applied. Does nothing by default.</summary>
		protected virtual void OnSkipped(TResponse response)
		{
		}

		/// <summary>Called when there is no response, or it has nothing to do. Does nothing by default.</summary>
		protected virtual void OnNothingToDo(TResponse response)
		{
		}
	}
}
