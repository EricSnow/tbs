using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.UI
{
	/// <summary>A unit sliding on screen from the tile it was on to where it is now.</summary>
	/// <param name="Unit">The unit, already on its new tile.</param>
	/// <param name="Path">The tiles it goes through (#148), the one it slides from first.</param>
	internal readonly record struct UnitSlide(Unit Unit, IReadOnlyList<Point> Path)
	{
		/// <summary>
		/// Whether there is a slide to see: the unit is on another tile, still on the map, and seen
		/// there by the player who is looking (#186). It has left the map if it was destroyed,
		/// boarded a carrier or merged.
		/// </summary>
		public bool IsVisible(GameSession session) =>
			Unit.Position != Path[0] && session.VisibleUnitAt(Unit.Position) == Unit;
	}
}
