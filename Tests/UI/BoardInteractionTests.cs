using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;
using TBS.UI;

namespace TBS.Tests.UI
{
	/// <summary>What clicks on the battle map do (#120), on a 9×9 board of plains with red to play.</summary>
	[TestClass]
	public class BoardInteractionTests
	{
		private static readonly Point OffTheMap = new Point(-1, -1);

		private Player _red;
		private Player _blue;
		private Board _board;
		private GameSession _session;
		private BoardInteraction _clicks;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(9, 9, _red, _blue);
			_board.AddUnit("Infantry", _blue, 8, 8);
		}

		/// <summary>Starts the game, once the board is set up; with fog of war (#186) if <paramref name="foggy"/>.</summary>
		private void Start(bool foggy = false)
		{
			_session = new GameSession(_board.Players, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog) { IsFoggy = foggy };
			_clicks = new BoardInteraction(_session);
		}

		private void LeftClick(int x, int y) => _clicks.LeftClick(new Point(x, y));

		private void RightClick(int x, int y) => _clicks.RightClick(new Point(x, y));

		/// <summary>Puts a unit aboard a carrier on the board, as it would be at the start of a turn.</summary>
		private Unit Aboard(string type, Unit carrier)
		{
			var unit = _board.AddUnit(type, carrier.Player, carrier.Position.X, carrier.Position.Y);
			_board.Units.Remove(unit);
			unit.BoardAtStart(carrier);
			return unit;
		}

		/// <summary>Selects a unit, opens its menu on a tile, and chooses an action.</summary>
		private (string Message, UnitSlide? Slide) Order(Unit unit, int x, int y, string action)
		{
			_clicks.LeftClick(unit.Position);
			Assert.AreSame(unit, _session.SelectedUnit);
			LeftClick(x, y);
			return Choose(action);
		}

		/// <summary>Moves the cursor over tiles, which steers the selected unit's path.</summary>
		private void Hover(params Point[] tiles)
		{
			foreach (var tile in tiles)
				_session.UpdateMovePath(tile);
		}

		private (string Message, UnitSlide? Slide) Choose(string action)
		{
			var entry = _clicks.Menu.Actions.ToList().IndexOf(action);
			Assert.AreNotEqual(-1, entry, action + " isn't in the menu");
			return _clicks.Choose(entry);
		}

		/// <summary>Checks that a unit slides through these tiles.</summary>
		private static void AssertSlide(UnitSlide? slide, Unit unit, params Point[] path)
		{
			Assert.IsNotNull(slide);
			Assert.AreSame(unit, slide.Value.Unit);
			CollectionAssert.AreEqual(path, slide.Value.Path.ToArray());
		}

		private void AssertMenu(string context, params string[] actions)
		{
			Assert.IsNotNull(_clicks.Menu);
			Assert.AreEqual(context, _clicks.Menu.Context);
			CollectionAssert.AreEqual(actions, _clicks.Menu.Actions.ToArray());
		}

		[TestMethod]
		public void Constructor_NeedsASession()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => new BoardInteraction(null));
		}

		// ----- Left click

		[TestMethod]
		public void LeftClick_OnAUnitThatCanPlay_SelectsIt()
		{
			var tank = _board.AddUnit("Tank", _red, 2, 2);
			Start();

			LeftClick(2, 2);

			Assert.AreSame(tank, _session.SelectedUnit);
			Assert.IsNull(_clicks.Menu);
		}

		[TestMethod]
		public void LeftClick_OffTheMap_DoesNothing()
		{
			var tank = _board.AddUnit("Tank", _red, 2, 2);
			Start();
			LeftClick(2, 2);

			_clicks.LeftClick(OffTheMap);

			Assert.AreSame(tank, _session.SelectedUnit);
			Assert.IsNull(_clicks.Menu);
		}

		[TestMethod]
		public void LeftClick_WhereTheSelectedUnitCanMove_OpensItsMenu()
		{
			_board.AddUnit("Tank", _red, 2, 2);
			Start();
			LeftClick(2, 2);

			LeftClick(3, 2);

			AssertMenu(GameSession.ContextMove, GameSession.ActionMove, GameSession.ActionMoveDefend, GameSession.ActionCancel);
		}

		[TestMethod]
		public void LeftClick_OnAnEnemyTheSelectedUnitCanAttack_OpensItsMenu()
		{
			_board.AddUnit("Artillery", _red, 2, 2);
			_board.AddUnit("Tank", _blue, 4, 2);
			Start();
			LeftClick(2, 2);

			LeftClick(4, 2);

			AssertMenu(GameSession.ContextDistanceAttack, GameSession.ActionAttack, GameSession.ActionCancel);
		}

		[TestMethod]
		public void LeftClick_WhereTheSelectedUnitCanDoNothing_OpensNoMenuAndKeepsIt()
		{
			// A tank can neither board nor join the infantry it could drive past.
			var tank = _board.AddUnit("Tank", _red, 2, 2);
			_board.AddUnit("Infantry", _red, 3, 2);
			Start();
			LeftClick(2, 2);

			LeftClick(3, 2);

			Assert.IsNull(_clicks.Menu);
			Assert.AreSame(tank, _session.SelectedUnit);
		}

		[TestMethod]
		public void LeftClick_OutOfTheSelectedUnitsReach_DeselectsIt()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			Start();
			LeftClick(0, 0);

			LeftClick(7, 7);

			Assert.IsNull(_session.SelectedUnit);
			Assert.IsNull(_clicks.Menu);
		}

		[TestMethod]
		public void LeftClick_OnAnotherUnitOutOfReachThatCanStillPlay_KeepsTheSelection()
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _red, 7, 7);
			Start();
			LeftClick(0, 0);

			LeftClick(7, 7);

			Assert.AreSame(infantry, _session.SelectedUnit);
			Assert.IsNull(_clicks.Menu);
		}

		[TestMethod]
		public void LeftClick_OnAFreeFactory_OpensTheBuildMenu()
		{
			_board.AddBuilding(BuildingType.Factory, _red, 4, 4);
			Start();

			LeftClick(4, 4);

			Assert.AreEqual(GameSession.ContextBuild, _clicks.Menu.Context);
		}

		[TestMethod]
		public void LeftClick_OnAnEmptyTile_OpensTheEndTurnMenu()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			Start();

			LeftClick(4, 4);

			AssertMenu(GameSession.ContextEndTurn, GameSession.ActionEndTurn);
		}

		[TestMethod]
		public void LeftClick_OnAUnitThatHasPlayedOrAnEnemy_OpensTheEndTurnMenu()
		{
			_board.AddUnit("Infantry", _red, 0, 0).Moved = true;
			_session = new GameSession(_board.Players, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog, 1, 1);
			_clicks = new BoardInteraction(_session);

			LeftClick(0, 0);
			AssertMenu(GameSession.ContextEndTurn, GameSession.ActionEndTurn);
			_clicks.CloseMenu();

			LeftClick(8, 8);
			AssertMenu(GameSession.ContextEndTurn, GameSession.ActionEndTurn);
		}

		[TestMethod]
		public void LeftClick_ThatClosesAMenu_DoesntAlsoSelect()
		{
			_board.AddUnit("Tank", _red, 2, 2);
			Start();
			LeftClick(5, 5);
			Assert.IsNotNull(_clicks.Menu);

			LeftClick(2, 2);

			Assert.IsNull(_clicks.Menu);
			Assert.IsNull(_session.SelectedUnit);
		}

		// ----- Right click

		[TestMethod]
		public void RightClick_WithAMenuOpen_OnlyClosesIt()
		{
			var tank = _board.AddUnit("Tank", _red, 2, 2);
			Start();
			LeftClick(2, 2);
			LeftClick(3, 2);

			RightClick(8, 8);

			Assert.IsNull(_clicks.Menu);
			Assert.IsNull(_clicks.RangeUnit);
			Assert.AreSame(tank, _session.SelectedUnit);
		}

		[TestMethod]
		public void RightClick_OnAUnit_ShowsItsRangeUntilReleased()
		{
			var enemy = _board.AddUnit("Artillery", _blue, 4, 4);
			_board.AddUnit("Infantry", _red, 0, 0);
			Start();
			Assert.IsFalse(_clicks.ShowsRange(4, 2));

			RightClick(4, 4);

			Assert.AreSame(enemy, _clicks.RangeUnit);
			Assert.IsTrue(_clicks.ShowsRange(4, 2), "2 tiles away");
			Assert.IsFalse(_clicks.ShowsRange(4, 3), "too close");

			_clicks.RightRelease();

			Assert.IsNull(_clicks.RangeUnit);
			Assert.IsFalse(_clicks.ShowsRange(4, 2));
		}

		[TestMethod]
		public void RightClick_WithFog_OnAnEnemyThePlayerDoesntSee_IsAsOnAnEmptyTile()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			Start(foggy: true);
			LeftClick(0, 0);

			RightClick(8, 8); // blue's Infantry, out of sight

			Assert.IsNull(_clicks.RangeUnit, "its range would give it away");
			Assert.IsNull(_session.SelectedUnit, "deselects, as on an empty tile");
			Assert.IsFalse(tank.Moved);
		}

		[TestMethod]
		public void RightClick_OnTheSelectedUnit_LeavesOutTheTilesItCanMoveTo()
		{
			_board.AddUnit("Infantry", _red, 4, 4);
			Start();
			LeftClick(4, 4);

			RightClick(4, 4);

			Assert.IsFalse(_clicks.ShowsRange(4, 1), "3 tiles away: it can move there");
			Assert.IsTrue(_clicks.ShowsRange(4, 0), "4 tiles away");
			Assert.IsFalse(_clicks.ShowsRange(3, 0), "5 tiles away");
		}

		[TestMethod]
		public void RightClick_OnAnotherUnit_ShowsItsWholeRangeOverTheSelectedUnitsMoves()
		{
			_board.AddUnit("Infantry", _red, 4, 2);
			_board.AddUnit("Artillery", _blue, 4, 4);
			Start();
			LeftClick(4, 2);

			RightClick(4, 4);

			Assert.IsTrue(_session.AvailableMoves[3, 3]);
			Assert.IsTrue(_clicks.ShowsRange(3, 3));
		}

		[TestMethod]
		public void RightClick_WhereThereIsNoUnit_Deselects()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			Start();
			LeftClick(0, 0);
			RightClick(1, 1);
			Assert.IsNull(_session.SelectedUnit);

			LeftClick(0, 0);
			Assert.IsNotNull(_session.SelectedUnit);
			_clicks.RightClick(OffTheMap);
			Assert.IsNull(_session.SelectedUnit);
		}

		// ----- Choosing an entry

		[TestMethod]
		public void Choose_ClosesTheMenuAndCarriesOutTheEntry()
		{
			_board.AddBuilding(BuildingType.Factory, _red, 4, 4);
			_red.Money = 100000;
			Start();
			LeftClick(4, 4);

			var (message, slide) = Choose("Infantry");

			Assert.IsNull(message);
			Assert.IsNull(slide, "a new unit doesn't slide");
			Assert.IsNull(_clicks.Menu);
			Assert.AreEqual("Infantry", _session.UnitAt(new Point(4, 4))?.Type);
		}

		[TestMethod]
		public void Choose_EndTurn_PassesTheTurn()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			Start();
			LeftClick(4, 4);

			var (message, slide) = Choose(GameSession.ActionEndTurn);

			Assert.IsNull(message);
			Assert.IsNull(slide);
			Assert.AreEqual(2, _session.CurrentPlayerNumber);
		}

		[TestMethod]
		public void Choose_Cancel_KeepsTheUnitSelectedWhereItIs()
		{
			var tank = _board.AddUnit("Tank", _red, 2, 2);
			Start();

			var (message, slide) = Order(tank, 3, 2, GameSession.ActionCancel);

			Assert.IsNull(message);
			Assert.IsNull(slide);
			Assert.AreSame(tank, _session.SelectedUnit);
			Assert.AreEqual(new Point(2, 2), tank.Position);
		}

		[TestMethod]
		[DataRow(GameSession.ActionMove)]
		[DataRow(GameSession.ActionMoveDefend)]
		public void Choose_AMove_SlidesTheUnitFromWhereItWas(string action)
		{
			var tank = _board.AddUnit("Tank", _red, 2, 2);
			Start();

			var (message, slide) = Order(tank, 4, 2, action);

			Assert.IsNull(message);
			AssertSlide(slide, tank, new Point(2, 2), new Point(3, 2), new Point(4, 2));
			Assert.AreEqual(new Point(4, 2), tank.Position);
		}

		[TestMethod]
		public void Choose_AMove_SlidesAlongThePathThePlayerSteered()
		{
			var tank = _board.AddUnit("Tank", _red, 2, 2);
			Start();
			LeftClick(2, 2);
			Hover(new Point(2, 3), new Point(3, 3), new Point(4, 3), new Point(4, 2));
			LeftClick(4, 2);

			var (_, slide) = Choose(GameSession.ActionMove);

			AssertSlide(slide, tank, new Point(2, 2), new Point(2, 3), new Point(3, 3), new Point(4, 3), new Point(4, 2));
		}

		[TestMethod]
		public void Choose_AnAttackAfterMoving_SlidesAlongThePathUpToTheTarget()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 2, 1);
			Start();
			LeftClick(0, 0);
			Hover(new Point(0, 1), new Point(1, 1), new Point(2, 1));
			LeftClick(2, 1);

			var (_, slide) = Choose(GameSession.ActionAttack);

			AssertSlide(slide, tank, new Point(0, 0), new Point(0, 1), new Point(1, 1));
		}

		[TestMethod]
		public void Choose_CaptureAfterMoving_Slides()
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			_board.AddBuilding(BuildingType.City, null, 2, 0);
			Start();

			var (_, slide) = Order(infantry, 2, 0, GameSession.ActionCapture);

			AssertSlide(slide, infantry, new Point(0, 0), new Point(1, 0), new Point(2, 0));
		}

		[TestMethod]
		public void Choose_CaptureOnTheSpot_DoesntSlide()
		{
			var infantry = _board.AddUnit("Infantry", _red, 2, 0);
			_board.AddBuilding(BuildingType.City, null, 2, 0);
			Start();

			var (_, slide) = Order(infantry, 2, 0, GameSession.ActionCapture);

			Assert.IsNull(slide);
		}

		[TestMethod]
		public void Choose_AttackAfterMoving_Slides()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 3, 0);
			Start();

			var (_, slide) = Order(tank, 3, 0, GameSession.ActionAttack);

			Assert.AreEqual(new Point(2, 0), tank.Position);
			AssertSlide(slide, tank, new Point(0, 0), new Point(1, 0), new Point(2, 0));
		}

		[TestMethod]
		public void Choose_AttackOnTheSpot_DoesntSlide()
		{
			var artillery = _board.AddUnit("Artillery", _red, 2, 2);
			_board.AddUnit("Tank", _blue, 4, 2);
			Start();

			var (_, slide) = Order(artillery, 4, 2, GameSession.ActionAttack);

			Assert.IsTrue(artillery.Moved);
			Assert.IsNull(slide);
		}

		[TestMethod]
		public void Choose_AnAttackTheUnitDoesntSurvive_DoesntSlide()
		{
			// A Cruise Missile moves next to its target and is used up by attacking.
			var missile = _board.AddUnit("Cruise Missile", _red, 0, 0);
			_board.AddUnit("War Tank", _blue, 3, 0);
			Start();

			var (_, slide) = Order(missile, 3, 0, GameSession.ActionAttack);

			CollectionAssert.DoesNotContain(_session.Units.ToList(), missile);
			Assert.IsNull(slide);
		}

		[TestMethod]
		public void Choose_BoardOrMerge_DoesntSlide()
		{
			var passenger = _board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Rig", _red, 2, 0);
			var joining = _board.AddUnit("Tank", _red, 0, 4);
			_board.AddUnit("Tank", _red, 2, 4).Life = 50;
			Start();

			Assert.AreEqual((null, null), Order(passenger, 2, 0, GameSession.ActionBoard));
			Assert.AreEqual((null, null), Order(joining, 2, 4, GameSession.ActionMerge));

			CollectionAssert.DoesNotContain(_session.Units.ToList(), passenger);
			CollectionAssert.DoesNotContain(_session.Units.ToList(), joining);
		}

		[TestMethod]
		public void Choose_DropAfterMoving_SlidesTheCarrier()
		{
			var rig = _board.AddUnit("Rig", _red, 0, 0);
			Aboard("Infantry", rig);
			Start();

			var (message, slide) = Order(rig, 2, 0, GameSession.ActionDrop);

			Assert.IsNull(message);
			AssertSlide(slide, rig, new Point(0, 0), new Point(1, 0), new Point(2, 0));
		}

		[TestMethod]
		public void Choose_DropOnTheCarriersOwnTile_DoesntSlide()
		{
			var rig = _board.AddUnit("Rig", _red, 2, 2);
			Aboard("Infantry", rig);
			Start();

			var (_, slide) = Order(rig, 2, 2, GameSession.ActionDrop);

			Assert.AreEqual(0, rig.Cargo.Count);
			Assert.IsNull(slide);
		}

		[TestMethod]
		public void Choose_ADropWithNoRoom_SaysSoAndDoesntSlide()
		{
			for (var y = 0; y < 9; ++y)
				for (var x = 0; x < 9; ++x)
					_board.Set(x, y, "Sea");
			_board.Set(3, 3, "Beach");
			var lander = _board.AddUnit("Lander", _red, 5, 3);
			Aboard("Tank", lander);
			Start();

			var (message, slide) = Order(lander, 3, 3, GameSession.ActionDrop);

			Assert.AreEqual(Strings.Drop_NoRoom, message);
			Assert.IsNull(slide);
			Assert.AreSame(lander, _session.SelectedUnit);
		}

		// ----- Next unit (#152)

		[TestMethod]
		public void SelectNextUnit_WithNoneSelected_SelectsTheFirstReadyUnit_AndShowsItsMoves()
		{
			var moved = _board.AddUnit("Infantry", _red, 0, 0);
			var first = _board.AddUnit("Infantry", _red, 2, 2);
			_board.AddUnit("Infantry", _red, 4, 4);
			Start();
			moved.Moved = true;

			Assert.AreSame(first, _clicks.SelectNextUnit(false));

			Assert.AreSame(first, _session.SelectedUnit);
			Assert.IsTrue(_session.AvailableMoves[2, 3], "its moves are worked out, as for a click");
		}

		[TestMethod]
		public void SelectNextUnit_GoesForwardsThroughTheReadyUnits_SkippingOthers_AndWrapsRound()
		{
			var a = _board.AddUnit("Infantry", _red, 0, 0);
			var moved = _board.AddUnit("Infantry", _red, 1, 0);
			var b = _board.AddUnit("Infantry", _red, 2, 0);
			var c = _board.AddUnit("Infantry", _red, 3, 0);
			Start();
			moved.Moved = true;

			Assert.AreSame(a, _clicks.SelectNextUnit(false));
			Assert.AreSame(b, _clicks.SelectNextUnit(false), "skips the unit that has moved and blue's");
			Assert.AreSame(c, _clicks.SelectNextUnit(false));
			Assert.AreSame(a, _clicks.SelectNextUnit(false), "wraps round");
		}

		[TestMethod]
		public void SelectNextUnit_Backwards_GoesTheOtherWay_StartingFromTheLast()
		{
			var a = _board.AddUnit("Infantry", _red, 0, 0);
			var b = _board.AddUnit("Infantry", _red, 2, 0);
			var c = _board.AddUnit("Infantry", _red, 3, 0);
			Start();

			Assert.AreSame(c, _clicks.SelectNextUnit(true));
			Assert.AreSame(b, _clicks.SelectNextUnit(true));
			Assert.AreSame(a, _clicks.SelectNextUnit(true));
			Assert.AreSame(c, _clicks.SelectNextUnit(true), "wraps round");
			Assert.AreSame(a, _clicks.SelectNextUnit(false));
		}

		[TestMethod]
		public void SelectNextUnit_FromAUnitTheyClicked_GoesToTheOneAfterIt_AndDropsItsPath()
		{
			var a = _board.AddUnit("Infantry", _red, 0, 0);
			var b = _board.AddUnit("Infantry", _red, 4, 4);
			Start();
			_clicks.LeftClick(a.Position);
			Hover(new Point(1, 0));
			Assert.IsNotNull(_session.MovePath);

			Assert.AreSame(b, _clicks.SelectNextUnit(false));

			Assert.IsNull(_session.MovePath);
		}

		[TestMethod]
		public void SelectNextUnit_AfterAUnitHasMoved_GoesToTheNextReadyOne()
		{
			var a = _board.AddUnit("Infantry", _red, 0, 0);
			var b = _board.AddUnit("Infantry", _red, 4, 4);
			var c = _board.AddUnit("Infantry", _red, 6, 6);
			Start();
			Assert.AreSame(a, _clicks.SelectNextUnit(false));
			Assert.AreSame(b, _clicks.SelectNextUnit(false));
			LeftClick(4, 5);
			Choose(GameSession.ActionMove);
			Assert.IsTrue(b.Moved);

			Assert.AreSame(a, _clicks.SelectNextUnit(false), "nothing is selected once b has moved, so it starts again");
			Assert.AreSame(c, _clicks.SelectNextUnit(false), "b has moved, so it's skipped");
			Assert.AreSame(a, _clicks.SelectNextUnit(false));
		}

		[TestMethod]
		public void SelectNextUnit_WhenTheSelectedUnitIsDestroyed_StartsFromAnEnd()
		{
			var a = _board.AddUnit("Infantry", _red, 0, 0);
			var b = _board.AddUnit("Infantry", _red, 4, 4);
			var c = _board.AddUnit("Infantry", _red, 6, 6);
			Start();
			_clicks.SelectNextUnit(false);
			_clicks.SelectNextUnit(false);
			Assert.AreSame(b, _session.SelectedUnit);

			_board.Units.Remove(b);

			Assert.AreSame(c, _clicks.SelectNextUnit(true), "backwards from the end");
			_board.Units.Remove(c);
			Assert.AreSame(a, _clicks.SelectNextUnit(false), "forwards from the start");
		}

		[TestMethod]
		public void SelectNextUnit_WithASingleReadyUnit_KeepsItSelected()
		{
			var only = _board.AddUnit("Infantry", _red, 2, 2);
			Start();

			Assert.AreSame(only, _clicks.SelectNextUnit(false));
			Assert.AreSame(only, _clicks.SelectNextUnit(false));
			Assert.AreSame(only, _clicks.SelectNextUnit(true));
			Assert.AreSame(only, _session.SelectedUnit);
		}

		[TestMethod]
		public void SelectNextUnit_WithNoReadyUnits_DoesNothing()
		{
			var a = _board.AddUnit("Infantry", _red, 2, 2);
			Start();
			a.Moved = true;

			Assert.IsNull(_clicks.SelectNextUnit(false));
			Assert.IsNull(_clicks.SelectNextUnit(true));
			Assert.IsNull(_session.SelectedUnit);
		}

		[TestMethod]
		public void SelectNextUnit_WithAMenuOpen_DoesNothing()
		{
			_board.AddUnit("Infantry", _red, 2, 2);
			Start();
			LeftClick(5, 5);
			Assert.IsNotNull(_clicks.Menu);

			Assert.IsNull(_clicks.SelectNextUnit(false));

			Assert.IsNull(_session.SelectedUnit);
			Assert.IsNotNull(_clicks.Menu, "the menu stays open");
		}

		[TestMethod]
		public void SelectNextUnit_DuringAnAIsTurn_DoesNothing()
		{
			var ai = new PlayerAI(1, 1);
			_board = new Board(9, 9, ai, _blue);
			_board.AddUnit("Infantry", ai, 0, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			Start();
			Assert.IsTrue(_session.IsAITurn);

			Assert.IsNull(_clicks.SelectNextUnit(false));
			Assert.IsNull(_session.SelectedUnit);
		}

		[TestMethod]
		public void TakeBack_PutsTheUnitBack_AndClosesTheMenuAndTheRange()
		{
			var tank = _board.AddUnit("Tank", _red, 2, 2);
			Start();
			Order(tank, 3, 2, GameSession.ActionMove);
			RightClick(3, 2);
			Assert.IsNotNull(_clicks.RangeUnit);
			LeftClick(6, 6);
			Assert.IsNotNull(_clicks.Menu);

			Assert.IsTrue(_clicks.TakeBack());

			Assert.AreEqual(new Point(2, 2), tank.Position);
			Assert.IsNull(_clicks.Menu);
			Assert.IsNull(_clicks.RangeUnit);
			Assert.AreSame(tank, _clicks.SelectNextUnit(false), "it can act again");
		}

		[TestMethod]
		public void TakeBack_WithNothingToTakeBack_LeavesTheMenuOpen()
		{
			Start();
			LeftClick(6, 6);
			Assert.IsNotNull(_clicks.Menu);

			Assert.IsFalse(_clicks.TakeBack());

			Assert.IsNotNull(_clicks.Menu);
		}

		/// <summary>The path is worked out again even when the cursor is still where the move ended.</summary>
		[TestMethod]
		public void TakeBack_ThenTheSameMoveAgain_ShowsItsPath()
		{
			var tank = _board.AddUnit("Tank", _red, 2, 2);
			Start();
			var there = new Point(4, 2);
			_clicks.LeftClick(tank.Position);
			Hover(there);
			LeftClick(there.X, there.Y);
			Choose(GameSession.ActionMove);
			_clicks.TakeBack();

			_clicks.SelectNextUnit(false);
			Hover(there);

			Assert.AreEqual(there, _session.MovePath.Last().Position);
		}

		[TestMethod]
		public void SelectNextUnit_SkipsUnitsAboardACarrier()
		{
			var rig = _board.AddUnit("Rig", _red, 2, 2);
			Aboard("Infantry", rig);
			Start();

			Assert.AreSame(rig, _clicks.SelectNextUnit(false));
			Assert.AreSame(rig, _clicks.SelectNextUnit(false), "the infantry aboard isn't on the map");
		}
	}
}
