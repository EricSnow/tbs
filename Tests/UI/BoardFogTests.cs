using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.UI;

namespace TBS.Tests.UI
{
	/// <summary>
	/// What the battle map shows under fog of war (#186), on a 10×3 board of plains with a red
	/// Infantry (vision 2) at (1, 1).
	/// </summary>
	[TestClass]
	public class BoardFogTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(10, 3, _red, _blue);
			_board.AddUnit("Infantry", _red, 1, 1);
		}

		private GameSession Session(bool foggy) =>
			new GameSession(_board.Players, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog) { IsFoggy = foggy };

		[TestMethod]
		public void NeedsASession()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => new BoardFog(null));
		}

		[TestMethod]
		public void WithoutFog_EveryTileAndUnitIsShown()
		{
			var far = _board.AddUnit("Infantry", _blue, 9, 1);

			var fog = new BoardFog(Session(false));

			Assert.AreEqual(Color.White, fog.TintAt(new Point(9, 1)));
			Assert.IsTrue(fog.Shows(far));
		}

		[TestMethod]
		public void WithFog_TilesOutOfSightAreDarker()
		{
			var fog = new BoardFog(Session(true));

			Assert.AreEqual(Color.White, fog.TintAt(new Point(3, 1)), "2 tiles away");
			Assert.AreEqual(BoardFog.Unseen, fog.TintAt(new Point(4, 1)), "3 tiles away");
			Assert.AreNotEqual(Color.White, BoardFog.Unseen);
		}

		[TestMethod]
		public void WithFog_OnlyTheUnitsThePlayerSeesAreShown()
		{
			var near = _board.AddUnit("Infantry", _blue, 3, 1);
			var far = _board.AddUnit("Infantry", _blue, 9, 1);
			var own = _board.AddUnit("Infantry", _red, 6, 0); // 4 tiles from far: too far to see it

			var fog = new BoardFog(Session(true));

			Assert.IsTrue(fog.Shows(near));
			Assert.IsFalse(fog.Shows(far));
			Assert.IsTrue(fog.Shows(own), "the player's own units, wherever they are");
		}

		[TestMethod]
		public void DuringAnAITurn_TheLastHumanIsLooking()
		{
			var ai = new PlayerAI(2, 2);
			_board = new Board(10, 3, _red, ai);
			_board.AddUnit("Infantry", _red, 1, 1);
			var far = _board.AddUnit("Infantry", ai, 9, 1);
			var session = Session(true);
			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, new Point(1, 1));
			Assert.IsTrue(session.IsAITurn);

			var fog = new BoardFog(session);

			Assert.IsFalse(fog.Shows(far), "red doesn't see it, though the AI is playing it");
			Assert.AreEqual(BoardFog.Unseen, fog.TintAt(new Point(9, 1)));
		}

		[TestMethod]
		public void WithNoHumanLeft_EverythingIsShown()
		{
			var first = new PlayerAI(1, 1);
			var second = new PlayerAI(2, 2);
			_board = new Board(10, 3, first, second);
			_board.AddUnit("Infantry", first, 1, 1);
			var far = _board.AddUnit("Infantry", second, 9, 1);

			var fog = new BoardFog(Session(true));

			Assert.IsTrue(fog.Shows(far));
			Assert.AreEqual(Color.White, fog.TintAt(new Point(9, 1)));
		}
	}
}
