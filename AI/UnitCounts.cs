using System;
using System.Collections.Generic;
using System.Linq;

namespace TBS.AI
{
	/// <summary>How many units someone has, by category.</summary>
	public sealed record UnitCounts(int Land, int Sea, int Air)
	{
		/// <summary>No units at all.</summary>
		public static readonly UnitCounts None = new UnitCounts(0, 0, 0);

		internal int Total => Land + Sea + Air;

		/// <summary>How many units are in a category.</summary>
		internal int In(UnitCategory category) => category switch
		{
			UnitCategory.Land => Land,
			UnitCategory.Sea => Sea,
			UnitCategory.Air => Air,
			_ => throw new ArgumentOutOfRangeException(nameof(category)),
		};

		/// <summary>Counts units by their category.</summary>
		public static UnitCounts Of(IEnumerable<UnitCategory> units)
		{
			var list = units.ToList();
			return new UnitCounts(
				list.Count(c => c == UnitCategory.Land),
				list.Count(c => c == UnitCategory.Sea),
				list.Count(c => c == UnitCategory.Air));
		}
	}
}
