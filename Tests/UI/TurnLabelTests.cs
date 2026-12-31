using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.UI;

namespace TBS.Tests.UI
{
	/// <summary>The day and whose turn it is, in the top bar (#178).</summary>
	[TestClass]
	public class TurnLabelTests
	{
		[TestMethod]
		[DataRow(1, 1, "Day 1, Player 1's turn")]
		[DataRow(3, 2, "Day 3, Player 2's turn")]
		public void For_SaysTheDayAndWhoseTurnItIs(int turn, int currentPlayer, string expected)
		{
			var red = new Player(1, 1);
			var blue = new Player(2, 2);
			var board = new Board(3, 3, red, blue);
			board.AddUnit("Infantry", red, 0, 0);
			board.AddUnit("Infantry", blue, 2, 2);
			var session = new GameSession(board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog, turn, currentPlayer);

			Assert.AreEqual(expected, TurnLabel.For(session));
		}

		[TestMethod]
		public void For_WithADayLimit_SaysTheLastDayToo()
		{
			var board = new Board(3, 3, new Player(1, 1), new Player(2, 2));
			var session = new GameSession(board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog, 7, 2)
			{
				Rules = new MatchRules(15),
			};

			Assert.AreEqual("Day 7/15, Player 2's turn", TurnLabel.For(session));
		}
	}
}
