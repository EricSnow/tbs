using System.Collections.Generic;
using System.Linq;

namespace TBS.UI
{
	/// <summary>
	/// The life number drawn in a unit's bottom-right corner (#33), as digits of the
	/// life font, which only has single digits.
	/// </summary>
	internal static class LifeLabel
	{
		/// <summary>Width of a digit in the life font, in pixels.</summary>
		public const int DigitWidth = 8;

		/// <summary>The digits of a shown life (1 to 10), left to right.</summary>
		public static IReadOnlyList<int> Digits(int shownLife) =>
			shownLife.ToString().Select(c => c - '0').ToList();

		/// <summary>The x offset of each digit from the right edge of a tile, so the number ends there.</summary>
		public static int Offset(int digit, int digitCount) => -(digitCount - digit) * DigitWidth;
	}
}
