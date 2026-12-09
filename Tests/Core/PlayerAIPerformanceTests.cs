using System;
using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	/// <summary>
	/// Keeps the AI's turn fast on a large map (#12): its movement planning used to run
	/// one pathfinding search per tile in reach, for every enemy.
	/// </summary>
	[TestClass]
	public class PlayerAIPerformanceTests
	{
		private const int Size = 60;
		private static readonly string[] UnitTypes = { "Infantry", "Tank", "Artillery", "Recon", "Mech" };

		// TEMPORARY (#12): zero, so the CI annotation shows the time taken before the
		// optimisation. Step 6 sets a generous limit that still catches a regression.
		private static readonly TimeSpan Limit = TimeSpan.Zero;

		[TestMethod]
		public void Think_OnALargeMap_IsQuick()
		{
			var human = new Player(1, 1);
			var ai = new PlayerAI(2, 2);
			var board = LargeBoard(human, ai);

			var watch = Stopwatch.StartNew();
			ai.Think(board.Terrains, board.Buildings, board.Units);
			watch.Stop();

			Assert.IsTrue(watch.Elapsed < Limit,
				$"An AI turn on a {Size}×{Size} map with {board.Units.Count} units took {watch.Elapsed.TotalMilliseconds:0} ms.");
		}

		/// <summary>
		/// Mixed terrain with a river, neutral cities to capture, both headquarters, and
		/// 50 units a side facing each other across the middle.
		/// </summary>
		private static Board LargeBoard(Player human, Player ai)
		{
			var board = new Board(Size, Size, human, ai);
			for (var y = 0; y < Size; ++y)
				for (var x = 0; x < Size; ++x)
				{
					if (x == Size / 2)
						board.Set(x, y, y % 10 == 0 ? "BridgeRiver" : "River");
					else if ((x * 7 + y * 13) % 11 == 0)
						board.Set(x, y, "Wood");
					else if ((x * 5 + y * 3) % 17 == 0)
						board.Set(x, y, "Mountain");
				}

			board.AddBuilding("Headquarter", human, 2, Size / 2);
			board.AddBuilding("Headquarter", ai, Size - 3, Size / 2);
			for (var y = 5; y < Size; y += 10)
				for (var x = 10; x < Size; x += 10)
					board.AddBuilding("City", null, x, y);

			var n = 0;
			for (var y = 3; y < Size - 2; y += 6)
				for (var i = 0; i < 5; ++i, ++n)
				{
					AddUnit(board, UnitTypes[n % UnitTypes.Length], human, Size / 2 - 6 + i, y);
					AddUnit(board, UnitTypes[(n + 2) % UnitTypes.Length], ai, Size / 2 + 2 + i, y);
				}
			return board;
		}

		private static void AddUnit(Board board, string type, Player player, int x, int y)
		{
			board.Set(x, y, "Plains");
			board.AddUnit(type, player, x, y);
		}
	}
}
