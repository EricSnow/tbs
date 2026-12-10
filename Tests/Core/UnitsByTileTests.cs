using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Pathfinding;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class UnitsByTileTests
	{
		[TestMethod]
		public void At_FindsTheUnitOnATile_TheFirstOneWhenTheyShare()
		{
			var red = new Player(1, 1);
			var board = new Board(4, 4, red);
			var first = board.AddUnit("Lander", red, 1, 2);
			board.AddUnit("Infantry", red, 1, 2);

			var units = new UnitsByTile(board.Units);

			Assert.AreSame(first, units.At(new Point(1, 2)));
			Assert.IsNull(units.At(new Point(2, 1)));
		}

		[TestMethod]
		public void At_WithNoUnitsList_IsAlwaysNull()
		{
			Assert.IsNull(new UnitsByTile(null).At(Point.Zero));
		}
	}
}
