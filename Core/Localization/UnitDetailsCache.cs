using System.Collections.Generic;
using System.Globalization;
using TBS.Core.Units;

namespace TBS.Core.Localization
{
	/// <summary>
	/// Keeps the <see cref="UnitDetails"/> lines of the last unit asked for, so the
	/// information box doesn't build them again for every frame drawn (#93).
	/// </summary>
	public sealed class UnitDetailsCache
	{
		private (Unit Unit, int Life, int Rank, bool Defending, int Ammo, int Gas, CultureInfo Language) _shown;
		private IReadOnlyList<string> _lines;

		/// <summary>
		/// The unit's <see cref="UnitDetails.Lines"/>, built again only when the unit, what
		/// the lines say about it, or the language has changed since the last call.
		/// </summary>
		public IReadOnlyList<string> Lines(Unit unit)
		{
			// Everything in the lines that can change during a game; the rest comes from the unit's type.
			var shown = (unit, unit.ShownLife, unit.Rank, unit.Defending, unit.Ammo, unit.Gas, CultureInfo.CurrentUICulture);
			if (_lines == null || !shown.Equals(_shown))
			{
				_lines = UnitDetails.Lines(unit);
				_shown = shown;
			}
			return _lines;
		}
	}
}
