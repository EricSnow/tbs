using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Pathfinding;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	/// <summary>Move costs over the whole map by terrain alone (#165).</summary>
	[TestClass]
	public class TerrainReachTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			// Plains, a mountain at (1, 0) and sea along the right-hand side.
			_board = new Board(4, 3, _red, _blue);
			_board.Set(1, 0, "Mountain");
			for (var y = 0; y < 3; ++y)
				_board.Set(3, y, "Sea");
		}

		[TestMethod]
		public void From_PaysForEachTileEntered_IgnoresUnits_AndLeavesOutWhatTheUnitCantEnter()
		{
			_board.AddUnit("Tank", _blue, 0, 1);
			var infantry = _board.Catalog.Definition("Infantry");

			var costs = TerrainReach.From(_board.Battlefield, infantry, Point.Zero);

			Assert.AreEqual(0, costs[Point.Zero]);
			Assert.AreEqual(1, costs[new Point(0, 1)], "an enemy there doesn't count");
			Assert.AreEqual(2, costs[new Point(1, 0)], "a mountain costs Infantry 2");
			Assert.AreEqual(3, costs[new Point(2, 0)], "over the mountain, not around it");
			Assert.AreEqual(9, costs.Count, "no sea");
		}

		[TestMethod]
		public void Towards_PaysForEachTileEnteredUpToTheEnd_AndLeavesOutEndsTheUnitCantEnter()
		{
			var infantry = _board.Catalog.Definition("Infantry");

			var costs = TerrainReach.Towards(_board.Battlefield, infantry, new[] { new Point(2, 0), new Point(3, 2) });

			Assert.AreEqual(0, costs[new Point(2, 0)]);
			Assert.AreEqual(1, costs[new Point(1, 0)], "leaving the mountain is free; entering the plains costs 1");
			Assert.AreEqual(3, costs[Point.Zero], "mountain 2, then plains 1");
			Assert.IsFalse(costs.ContainsKey(new Point(3, 2)), "Infantry can't enter sea, so it can't get there");
			Assert.AreEqual(9, costs.Count);
		}
	}
}
