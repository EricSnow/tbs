using System;
using System.Collections.Generic;
using System.Linq;

namespace TBS.AI
{
	/// <summary>Everything <see cref="AttackDecision"/> needs to choose one unit's attack: every attack it could make.</summary>
	public sealed class AttackRequest
	{
		/// <param name="options">
		/// Every enemy the unit can reach and every tile it can attack each from, in the
		/// order ties should go: the first of several equally good attacks is chosen.
		/// </param>
		public AttackRequest(IEnumerable<AttackOption> options)
		{
			Options = (options ?? throw new ArgumentNullException(nameof(options))).ToList();
		}

		/// <summary>The attacks the unit could make, in the order given.</summary>
		public IReadOnlyList<AttackOption> Options { get; }
	}
}
