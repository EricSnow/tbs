using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.UI;

namespace TBS.Tests.UI
{
	/// <summary>The ranges shown for the unit under the cursor (#94).</summary>
	[TestClass]
	public class HoverRangesTests
	{
		private static readonly Point OffTheMap = new Point(-1, -1);

		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(9, 9, _red, _blue);
		}

		private static bool ShowsAnything(HoverRanges hover) =>
			Enumerable.Range(0, 9).Any(y => Enumerable.Range(0, 9).Any(x => hover.ShowsMove(x, y) || hover.ShowsAttack(x, y)));

		[TestMethod]
		public void NeedsASession()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => new HoverRanges(null));
		}

		[TestMethod]
		public void DirectUnit_ShowsAttacksBeyondItsMoves()
		{
			_board.AddUnit("Infantry", _red, 8, 8);
			_board.AddUnit("Infantry", _blue, 4, 4); // an enemy's ranges show too
			var hover = new HoverRanges(_board.Session());

			hover.Update(new Point(4, 4), true);

			Assert.IsTrue(hover.ShowsMove(4, 1), "3 tiles away");
			Assert.IsFalse(hover.ShowsAttack(4, 1), "it can move there");
			Assert.IsFalse(hover.ShowsMove(4, 0));
			Assert.IsTrue(hover.ShowsAttack(4, 0), "next to a tile it can move to");
			Assert.IsFalse(hover.ShowsAttack(3, 0), "5 tiles away");
		}

		[TestMethod]
		public void IndirectUnit_ShowsBothRangesWhereTheyOverlap()
		{
			_board.AddUnit("Artillery", _red, 4, 4);
			var hover = new HoverRanges(_board.Session());

			hover.Update(new Point(4, 4), true);

			Assert.IsTrue(hover.ShowsMove(4, 2));
			Assert.IsTrue(hover.ShowsAttack(4, 2));
			Assert.IsTrue(hover.ShowsMove(4, 3));
			Assert.IsFalse(hover.ShowsAttack(4, 3), "too near to fire at");
		}

		[TestMethod]
		public void UnarmedUnit_ShowsNoAttacks()
		{
			_board.AddUnit("Transport Copter", _red, 4, 4);
			var hover = new HoverRanges(_board.Session());

			hover.Update(new Point(4, 4), true);

			Assert.IsTrue(hover.ShowsMove(4, 4));
			Assert.IsFalse(hover.ShowsAttack(4, 4), "not its own tile");
		}

		[TestMethod]
		public void ShowsNothing_AwayFromUnits_OrWhenDisabled()
		{
			_board.AddUnit("Infantry", _red, 4, 4);
			var hover = new HoverRanges(_board.Session());
			Assert.IsFalse(ShowsAnything(hover), "before the first update");

			hover.Update(new Point(4, 4), true);
			Assert.IsTrue(ShowsAnything(hover));
			hover.Update(new Point(5, 4), true);
			Assert.IsFalse(ShowsAnything(hover), "empty tile");
			hover.Update(new Point(4, 4), true);
			hover.Update(OffTheMap, true);
			Assert.IsFalse(ShowsAnything(hover), "off the map");
			hover.Update(new Point(4, 4), true);
			hover.Update(new Point(4, 4), false);
			Assert.IsFalse(ShowsAnything(hover), "disabled");
		}

		[TestMethod]
		public void ShowsNothing_WhileAUnitIsSelected()
		{
			var unit = _board.AddUnit("Infantry", _red, 4, 4);
			_board.AddUnit("Infantry", _blue, 0, 0);
			var session = _board.Session();
			var hover = new HoverRanges(session);
			session.Select(unit);

			hover.Update(Point.Zero, true);
			Assert.IsFalse(ShowsAnything(hover));

			session.ClearSelection();
			hover.Update(Point.Zero, true);
			Assert.IsTrue(ShowsAnything(hover));
		}

		[TestMethod]
		public void WithFog_AnEnemyThePlayerDoesntSee_ShowsNothing()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = new GameSession(_board.Players, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog) { IsFoggy = true };
			var hover = new HoverRanges(session);

			hover.Update(new Point(8, 8), true);

			Assert.IsFalse(ShowsAnything(hover), "its ranges would give it away");
		}

		[TestMethod]
		public void ShowsNothing_DuringAnAITurn()
		{
			var ai = new PlayerAI(2, 2);
			var board = new Board(9, 9, _red, ai);
			board.AddUnit("Infantry", _red, 4, 4);
			board.AddUnit("Infantry", ai, 0, 0);
			var session = board.Session();
			var hover = new HoverRanges(session);
			hover.Update(new Point(4, 4), true);

			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, new Point(4, 4));
			Assert.IsTrue(session.IsAITurn);
			hover.Update(new Point(4, 4), true);

			Assert.IsFalse(ShowsAnything(hover));
		}

		[TestMethod]
		public void AfterBeingHidden_TheRangesAreWorkedOutAgain()
		{
			_board.AddUnit("Infantry", _red, 4, 4);
			var hover = new HoverRanges(_board.Session());
			hover.Update(new Point(4, 4), true);
			Assert.IsTrue(hover.ShowsMove(4, 3));

			_board.AddUnit("Infantry", _blue, 4, 3);
			hover.Update(new Point(4, 4), false);
			hover.Update(new Point(4, 4), true);

			Assert.IsFalse(hover.ShowsMove(4, 3), "an enemy is there now");
			Assert.IsTrue(hover.ShowsAttack(4, 3));
		}
	}
}
