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

		internal int this[UnitCategory category] =>
			category == UnitCategory.Land ? Land : category == UnitCategory.Sea ? Sea : Air;

		/// <summary>Counts units by their category.</summary>
		public static UnitCounts Of(IEnumerable<UnitCategory> units)
		{
			var list = units.ToList();
			return new UnitCounts(
				list.Count(c => c == UnitCategory.Land),
				list.Count(c => c == UnitCategory.Sea),
				list.Count(c => c == UnitCategory.Air));
		}

		/// <summary>The highest count in each category, taken separately (land from one player, air from another).</summary>
		internal static UnitCounts MostOfEach(IEnumerable<UnitCounts> counts)
		{
			var list = counts.Where(c => c != null).ToList();
			return list.Count == 0
				? None
				: new UnitCounts(list.Max(c => c.Land), list.Max(c => c.Sea), list.Max(c => c.Air));
		}
	}
}
