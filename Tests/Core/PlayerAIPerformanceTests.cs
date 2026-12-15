using System;
using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	/// <summary>
	/// Keeps the AI's turn fast on a large map (#12): its movement planning used to run
	/// one pathfinding search per tile in reach, for every enemy. So did
	/// selecting a unit (#93).
	/// </summary>
	[TestClass]
	public class PlayerAIPerformanceTests
	{
		private static readonly string[] UnitTypes = { "Infantry", "Tank", "Artillery", "Recon", "Mech" };

		// On CI (with coverage) a turn took 24–45 s before #12 and about 1 s after. The limit
		// leaves room for a slow runner but still fails if per-tile searches come back.
		private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

		// For all 80 units: without coverage, about 1.7 s before #93 and 0.02 s after.
		private static readonly TimeSpan SelectLimit = TimeSpan.FromSeconds(1);

		[TestMethod]
		public void Think_OnALargeMap_IsQuick()
		{
			var human = new Player(1, 1);
			var ai = new PlayerAI(2, 2);
			var board = LargeBoard.Create(human, ai, 5, UnitTypes);

			var watch = Stopwatch.StartNew();
			ai.Think(board.Terrains, board.Buildings, board.Units, board.Catalog);
			watch.Stop();

			Assert.IsTrue(watch.Elapsed < Limit,
				$"An AI turn on a {LargeBoard.Size}×{LargeBoard.Size} map with {board.Units.Count} units took {watch.Elapsed.TotalMilliseconds:0} ms.");
		}

		[TestMethod]
		public void Select_EveryUnitOnALargeMap_IsQuick()
		{
			var human = new Player(1, 1);
			var board = LargeBoard.Create(human, new PlayerAI(2, 2), 4, UnitTypes);
			Assert.AreEqual(80, board.Units.Count);
			var session = board.Session();

			var watch = Stopwatch.StartNew();
			foreach (var unit in board.Units)
				session.Select(unit);
			watch.Stop();

			Assert.IsTrue(watch.Elapsed < SelectLimit,
				$"Selecting {board.Units.Count} units took {watch.Elapsed.TotalMilliseconds:0} ms.");
		}
	}
}
