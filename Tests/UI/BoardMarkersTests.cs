using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.UI;

namespace TBS.Tests.UI
{
	/// <summary>What the battle map shows on each tile (#168), on a 9×9 board of plains with red to play.</summary>
	[TestClass]
	public class BoardMarkersTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;
		private GameSession _session;
		private BoardInteraction _clicks;
		private HoverRanges _hover;
		private BoardMarkers _markers;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(9, 9, _red, _blue);
			_board.AddUnit("Infantry", _blue, 8, 8);
		}

		/// <summary>Starts the game, once the board is set up.</summary>
		private void Start()
		{
			_session = _board.Session();
			_clicks = new BoardInteraction(_session);
			_hover = new HoverRanges(_session);
			_markers = new BoardMarkers(_session, _clicks, _hover);
		}

		private bool ShowsAnything() =>
			Enumerable.Range(0, 9).Any(y => Enumerable.Range(0, 9).Any(x => _markers.MarkersAt(x, y) != TileMarkers.None));

		[TestMethod]
		public void NeedsTheSessionAndBothRanges()
		{
			Start();
			Assert.ThrowsExactly<ArgumentNullException>(() => new BoardMarkers(null, _clicks, _hover));
			Assert.ThrowsExactly<ArgumentNullException>(() => new BoardMarkers(_session, null, _hover));
			Assert.ThrowsExactly<ArgumentNullException>(() => new BoardMarkers(_session, _clicks, null));
		}

		[TestMethod]
		public void NoSelection_ShowsNothing()
		{
			_board.AddUnit("Infantry", _red, 4, 4);
			Start();

			Assert.IsFalse(ShowsAnything());
		}

		[TestMethod]
		public void SelectedUnit_ShowsWhereItCanMove()
		{
			var unit = _board.AddUnit("Infantry", _red, 4, 4);
			Start();
			_session.Select(unit);

			Assert.AreEqual(TileMarkers.Move, _markers.MarkersAt(4, 1), "3 tiles away");
			Assert.AreEqual(TileMarkers.Move, _markers.MarkersAt(4, 4), "its own tile");
			Assert.AreEqual(TileMarkers.None, _markers.MarkersAt(4, 0), "4 tiles away");
		}

		[TestMethod]
		public void SelectedUnitThatHasMoved_ShowsNoMoves()
		{
			var unit = _board.AddUnit("Infantry", _red, 4, 4);
			Start();
			_session.Select(unit);

			unit.Moved = true;

			Assert.IsFalse(ShowsAnything());
		}

		[TestMethod]
		public void SelectedUnit_ShowsEnemiesItCanAttack_NotEveryTileInRange()
		{
			var unit = _board.AddUnit("Infantry", _red, 4, 4);
			_board.AddUnit("Infantry", _blue, 4, 1);
			Start();
			_session.Select(unit);
			Assert.AreEqual(2, _session.AvailableAttacks[1, 4], "an enemy it can hurt");
			Assert.AreEqual(1, _session.AvailableAttacks[0, 4], "in range, but empty");

			Assert.AreEqual(TileMarkers.Attack, _markers.MarkersAt(4, 1));
			Assert.AreEqual(TileMarkers.None, _markers.MarkersAt(4, 0));
		}

		[TestMethod]
		public void SelectedUnitThatHasMoved_StillShowsEnemiesItCanAttack()
		{
			var unit = _board.AddUnit("Infantry", _red, 4, 4);
			_board.AddUnit("Infantry", _blue, 4, 3);
			Start();
			_session.Select(unit);

			unit.Moved = true;

			Assert.AreEqual(TileMarkers.Attack, _markers.MarkersAt(4, 3));
			Assert.AreEqual(TileMarkers.None, _markers.MarkersAt(4, 4));
		}

		[TestMethod]
		public void RightClickRange_ShowsAsAttacks()
		{
			_board.AddUnit("Artillery", _blue, 4, 4);
			_board.AddUnit("Infantry", _red, 0, 0);
			Start();

			_clicks.RightClick(new Point(4, 4));

			Assert.AreEqual(TileMarkers.Attack, _markers.MarkersAt(4, 2), "2 tiles away");
			Assert.AreEqual(TileMarkers.None, _markers.MarkersAt(4, 3), "too close");

			_clicks.RightRelease();

			Assert.IsFalse(ShowsAnything());
		}

		[TestMethod]
		public void RightClickRange_OverTheSelectedUnitsMoves_ShowsBoth()
		{
			var unit = _board.AddUnit("Infantry", _red, 4, 2);
			_board.AddUnit("Artillery", _blue, 4, 4);
			Start();
			_session.Select(unit);

			_clicks.RightClick(new Point(4, 4));

			Assert.AreEqual(TileMarkers.Move | TileMarkers.Attack, _markers.MarkersAt(3, 3));
		}

		[TestMethod]
		public void HoveredUnit_ShowsItsMovesAndTheAttacksBeyond()
		{
			_board.AddUnit("Infantry", _red, 4, 4);
			Start();

			_hover.Update(new Point(4, 4), true);

			Assert.AreEqual(TileMarkers.Move, _markers.MarkersAt(4, 1), "3 tiles away");
			Assert.AreEqual(TileMarkers.Attack, _markers.MarkersAt(4, 0), "next to a tile it can move to");
			Assert.AreEqual(TileMarkers.None, _markers.MarkersAt(3, 0), "5 tiles away");
		}

		[TestMethod]
		public void HoveredIndirectUnit_ShowsBothWhereItsRangesOverlap()
		{
			_board.AddUnit("Artillery", _red, 4, 4);
			Start();

			_hover.Update(new Point(4, 4), true);

			Assert.AreEqual(TileMarkers.Move | TileMarkers.Attack, _markers.MarkersAt(4, 2));
		}
	}
}
