using System;
using System.Collections.Generic;

namespace TBS.Core.Units
{
	/// <summary>
	/// The ranks veteran units reach (#210): one for each enemy they destroy, up to
	/// <see cref="Highest"/>, each with its own <see cref="RankBonus"/>. Read from
	/// Ranks.json by <see cref="RanksReader"/>.
	/// </summary>
	internal sealed class Ranks
	{
		private readonly IReadOnlyList<RankBonus> _bonuses;

		/// <param name="bonuses">The bonuses of ranks 1, 2 and so on; rank 0 has none.</param>
		internal Ranks(IReadOnlyList<RankBonus> bonuses)
		{
			_bonuses = bonuses;
		}

		/// <summary>The highest rank a unit can reach; 0 when ranks are off.</summary>
		internal int Highest => _bonuses.Count;

		/// <summary>The bonus of a rank, from 0 (none) to <see cref="Highest"/>.</summary>
		/// <exception cref="ArgumentOutOfRangeException">There is no such rank.</exception>
		internal RankBonus Bonus(int rank)
		{
			if (rank < 0 || rank > Highest)
				throw new ArgumentOutOfRangeException(nameof(rank), rank, $"Ranks go from 0 to {Highest}.");
			return rank == 0 ? default : _bonuses[rank - 1];
		}
	}
}
