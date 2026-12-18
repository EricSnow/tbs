using Microsoft.Xna.Framework;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.UI
{
	/// <summary>A unit sliding on screen from the tile it was on to where it is now.</summary>
	/// <param name="Unit">The unit, already on its new tile.</param>
	/// <param name="From">The tile it slides from.</param>
	internal readonly record struct UnitSlide(Unit Unit, Point From)
	{
		/// <summary>
		/// Whether there is a slide to see: the unit is on another tile, and still on the map.
		/// It has left the map if it was destroyed, boarded a carrier or merged.
		/// </summary>
		public bool IsVisible(GameSession session) =>
			Unit.Position != From && session.Units.Contains(Unit);
	}
}
