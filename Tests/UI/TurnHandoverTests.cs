using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.UI;

namespace TBS.Tests.UI
{
	/// <summary>When the map is hidden between two people's turns (#186).</summary>
	[TestClass]
	public class TurnHandoverTests
	{
		/// <summary>A game on plains with an Infantry for each player, so nobody has lost.</summary>
		private static GameSession Game(bool foggy, params Player[] players)
		{
			var board = new Board(9, 9, players);
			for (var i = 0; i < players.Length; ++i)
				board.AddUnit("Infantry", players[i], 2 * i, 0);
			return new GameSession(board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog) { IsFoggy = foggy };
		}

		private static void EndTurn(GameSession session) =>
			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);

		[TestMethod]
		public void NeedsASession()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => new TurnHandover(null));
		}

		[TestMethod]
		public void TwoPeopleOnDifferentSides_TheMapIsHiddenUntilTheNextIsReady()
		{
			var red = new Player(1, 1);
			var blue = new Player(2, 2);
			var session = Game(true, red, blue);
			var handover = new TurnHandover(session);
			Assert.IsNull(handover.Waiting, "the first player is looking already");

			EndTurn(session);

			Assert.AreSame(blue, handover.Waiting);
			Assert.AreSame(blue, handover.Waiting, "until they are ready");
			handover.Continue();
			Assert.IsNull(handover.Waiting);

			EndTurn(session);
			Assert.AreSame(red, handover.Waiting, "and back again");
		}

		[TestMethod]
		public void WithoutFog_NothingIsHidden()
		{
			var session = Game(false, new Player(1, 1), new Player(2, 2));
			var handover = new TurnHandover(session);

			EndTurn(session);

			Assert.IsNull(handover.Waiting);
		}

		[TestMethod]
		public void OnePersonAgainstTheAI_NothingIsHidden()
		{
			var session = Game(true, new Player(1, 1), new PlayerAI(2, 2));
			var handover = new TurnHandover(session);

			EndTurn(session);
			Assert.IsTrue(session.IsAITurn);
			Assert.IsNull(handover.Waiting, "the person is still looking during the AI's turn");

			session.FinishAITurns();
			Assert.IsFalse(session.IsAITurn);
			Assert.IsNull(handover.Waiting, "the same person again");
		}

		[TestMethod]
		public void PeopleOnOneTeam_NothingIsHidden()
		{
			var red = new Player(1, 1) { Team = Team.Eagles };
			var blue = new Player(2, 2) { Team = Team.Eagles };
			var session = Game(true, red, blue, new PlayerAI(3, 3) { Team = Team.Cobras });
			var handover = new TurnHandover(session);

			EndTurn(session);

			Assert.AreSame(blue, session.Players[session.CurrentPlayerNumber - 1]);
			Assert.IsNull(handover.Waiting, "they see the same");
		}

		[TestMethod]
		public void AnAITurnBetweenTwoPeople_TheMapIsHiddenWhenTheNextPersonPlays()
		{
			var red = new Player(1, 1);
			var blue = new Player(3, 3);
			var session = Game(true, red, new PlayerAI(2, 2), blue);
			var handover = new TurnHandover(session);

			EndTurn(session);
			Assert.IsTrue(session.IsAITurn);
			Assert.IsNull(handover.Waiting, "red is still looking while the AI plays");

			session.FinishAITurns();

			Assert.AreSame(blue, handover.Waiting);
		}
	}
}
