using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	[TestClass]
	public class GameSessionTests
	{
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

		private static int Count(bool[,] tiles) => tiles.Cast<bool>().Count(t => t);
		private static int Count(int[,] tiles, int value) => tiles.Cast<int>().Count(t => t == value);

		// ----- Start of the game

		[TestMethod]
		public void Constructor_StartsOnDayOneWithPlayerOneAndPaysTheirIncome()
		{
			_board.AddBuilding(BuildingType.City, _red, 0, 0);
			_board.AddBuilding(BuildingType.City, _blue, 8, 8);

			var session = _board.Session();

			Assert.AreEqual(1, session.Turn);
			Assert.AreEqual(1, session.CurrentPlayerNumber);
			Assert.AreSame(_red, session.CurrentPlayer);
			Assert.AreEqual(1000, _red.Money);
			Assert.AreEqual(0, _blue.Money);
			Assert.AreEqual(9, session.Width);
			Assert.AreEqual(9, session.Height);
			Assert.IsNull(session.SelectedUnit);
			Assert.IsFalse(session.IsGameOver);
		}

		[TestMethod]
		public void Constructor_FromAMap()
		{
			var map = Map.Parse("test", MapTests.TwoPlayerMap(), GameData.CreateTerrains(), TestData.Catalog(), (i, v) => new Player(i + 1, v));

			var session = new GameSession(map);

			Assert.AreSame(map.Players, session.Players);
			Assert.AreSame(map.Units, session.Units);
			Assert.AreSame(map.Catalog, session.Catalog);
			Assert.AreEqual(map.Width, session.Width);
		}

		// ----- Lookups

		[TestMethod]
		public void UnitAt_BuildingAt_IsOnMap()
		{
			var unit = _board.AddUnit("Infantry", _red, 2, 3);
			var city = _board.AddBuilding(BuildingType.City, null, 4, 5);
			var session = _board.Session();

			Assert.AreSame(unit, session.UnitAt(new Point(2, 3)));
			Assert.IsNull(session.UnitAt(new Point(3, 2)));
			Assert.AreSame(city, session.BuildingAt(new Point(4, 5)));
			Assert.IsNull(session.BuildingAt(new Point(0, 0)));
			Assert.IsTrue(session.IsOnMap(new Point(8, 8)));
			Assert.IsFalse(session.IsOnMap(new Point(9, 0)));
			Assert.IsFalse(session.IsOnMap(new Point(0, 9)));
			Assert.IsFalse(session.IsOnMap(new Point(-1, 0)));
			Assert.IsFalse(session.IsOnMap(new Point(0, -1)));
		}

		// ----- Selection

		[TestMethod]
		public void CanSelect_OnlyTheCurrentPlayersReadyUnits()
		{
			var mine = _board.AddUnit("Infantry", _red, 0, 0);
			var moved = _board.AddUnit("Infantry", _red, 1, 0);
			var theirs = _board.AddUnit("Infantry", _blue, 8, 8);
			var session = _board.Session();
			moved.Moved = true;

			Assert.IsTrue(session.CanSelect(mine));
			Assert.IsFalse(session.CanSelect(moved));
			Assert.IsFalse(session.CanSelect(theirs));
			Assert.IsFalse(session.CanSelect(null));
		}

		[TestMethod]
		public void ReadyUnits_AreTheCurrentPlayersUnitsThatHaventMoved_InTheOrderOfUnits()
		{
			var first = _board.AddUnit("Infantry", _red, 0, 0);
			var moved = _board.AddUnit("Infantry", _red, 1, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			var last = _board.AddUnit("Tank", _red, 2, 0);
			var session = _board.Session();
			moved.Moved = true;

			CollectionAssert.AreEqual(new[] { first, last }, session.ReadyUnits.ToList());

			first.Moved = true;
			last.Moved = true;
			Assert.AreEqual(0, session.ReadyUnits.Count);
		}

		[TestMethod]
		public void ReadyUnits_AreNoneOnceTheGameIsOver()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			var session = _board.Session();

			Assert.IsTrue(session.CheckForGameOver(), "blue has no units and no buildings");

			Assert.AreEqual(0, session.ReadyUnits.Count);
		}

		[TestMethod]
		public void ReadyUnits_AreNoneDuringAnAIsTurn()
		{
			var ai = new PlayerAI(1, 1);
			var board = new Board(9, 9, ai, _blue);
			board.AddUnit("Infantry", ai, 0, 0);
			board.AddUnit("Infantry", _blue, 8, 8);
			var session = board.Session();

			Assert.IsTrue(session.IsAITurn);
			Assert.AreEqual(0, session.ReadyUnits.Count);
		}

		[TestMethod]
		public void CanSelect_NotWhileAnotherUnitWaitsForOrders()
		{
			var first = _board.AddUnit("Infantry", _red, 0, 0);
			var second = _board.AddUnit("Infantry", _red, 1, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = _board.Session();

			session.Select(first);

			Assert.IsFalse(session.CanSelect(second));
			first.Moved = true;
			Assert.IsTrue(session.CanSelect(second));
		}

		[TestMethod]
		public void Select_WorksOutMovesAndAttacks()
		{
			var infantry = _board.AddUnit("Infantry", _red, 4, 4);
			_board.AddUnit("Infantry", _blue, 4, 0);
			var session = _board.Session();

			session.Select(infantry);

			Assert.AreSame(infantry, session.SelectedUnit);
			Assert.AreEqual(25, Count(session.AvailableMoves), "3 tiles in every direction on plains");
			Assert.IsTrue(session.AvailableMoves[4, 4], "can stay put");
			Assert.AreEqual(2, session.AvailableAttacks[0, 4], "the enemy can be reached");
		}

		[TestMethod]
		public void ClearSelection_ForgetsTheUnitAndPath()
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = _board.Session();
			session.Select(infantry);
			session.UpdateMovePath(new Point(2, 0));

			session.ClearSelection();

			Assert.IsNull(session.SelectedUnit);
			Assert.IsNull(session.MovePath);
		}

		// ----- Movement and attack ranges

		[TestMethod]
		public void ComputeMoves_ExcludesEnemiesAndImpassableTerrain()
		{
			var infantry = _board.AddUnit("Infantry", _red, 4, 4);
			_board.AddUnit("Infantry", _blue, 5, 4);
			_board.Set(3, 4, "Sea");
			var session = _board.Session();

			var moves = session.ComputeMoves(infantry);

			Assert.IsFalse(moves[4, 5], "enemy");
			Assert.IsFalse(moves[4, 3], "sea");
			Assert.IsTrue(moves[4, 4]);
			Assert.IsTrue(moves[1, 4]);
			Assert.IsFalse(moves[0, 4], "too far");
		}

		[TestMethod]
		public void ComputeAttacks_DirectUnitsCanMoveThenAttack()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 6, 1);
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = _board.Session();

			var attacks = session.ComputeAttacks(tank);

			Assert.AreEqual(2, attacks[1, 6], "reachable enemy");
			Assert.AreEqual(0, attacks[8, 8], "out of reach");
			Assert.AreEqual(1, attacks[0, 7], "empty tile in reach");
			Assert.AreEqual(1, Count(attacks, 2), "exactly one enemy in reach");
		}

		[TestMethod]
		public void ComputeAttacks_IndirectUnitsFireOnlyFromWhereTheyAre()
		{
			var artillery = _board.AddUnit("Artillery", _red, 4, 4);
			_board.AddUnit("Infantry", _blue, 4, 6);
			_board.AddUnit("Infantry", _blue, 4, 5);
			var session = _board.Session();

			var attacks = session.ComputeAttacks(artillery);

			Assert.AreEqual(2, attacks[6, 4], "2 tiles away");
			Assert.AreEqual(0, attacks[5, 4], "too close");
			Assert.AreEqual(1, attacks[7, 4], "3 tiles away, empty");
			Assert.AreEqual(0, attacks[8, 4], "4 tiles away");
		}

		[TestMethod]
		[DataRow(true, DisplayName = "A friend that has moved")]
		[DataRow(false, DisplayName = "A friend that can still move (#110)")]
		public void ComputeAttacks_TilesHeldByFriendsDependOnReal(bool moved)
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			var friend = _board.AddUnit("Tank", _red, 2, 0);
			_board.AddUnit("Infantry", _blue, 3, 0);
			var session = _board.Session();
			friend.Moved = moved;

			Assert.AreEqual(2, session.ComputeAttacks(infantry, false)[0, 3], "preview: the friend's tile counts");
			Assert.AreEqual(0, session.ComputeAttacks(infantry, true)[0, 3], "the only tile next to the enemy is held by a friend");
		}

		// ----- Context menus for a selected unit

		private GameSession SelectAt(string type, int x, int y, out Unit unit)
		{
			unit = _board.AddUnit(type, _red, x, y);
			var session = _board.Session();
			session.Select(unit);
			return session;
		}

		[TestMethod]
		public void MenuForSelectedUnit_EmptyTile_Move()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out _);

			var menu = session.MenuForSelectedUnit(new Point(2, 0));

			Assert.AreEqual(GameSession.ContextMove, menu.Context);
			CollectionAssert.AreEqual(new[] { GameSession.ActionMove, GameSession.ActionMoveDefend, GameSession.ActionCancel }, menu.Actions.ToArray());
			Assert.IsNull(menu.Prices);
		}

		[TestMethod]
		public void MenuForSelectedUnit_EnemyBuilding_Capture()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			_board.AddBuilding(BuildingType.City, _blue, 2, 0);
			var session = SelectAt("Infantry", 0, 0, out _);

			var menu = session.MenuForSelectedUnit(new Point(2, 0));

			Assert.AreEqual(GameSession.ContextCapture, menu.Context);
			CollectionAssert.AreEqual(new[] { GameSession.ActionCapture, GameSession.ActionMove, GameSession.ActionMoveDefend, GameSession.ActionCancel }, menu.Actions.ToArray());
		}

		[TestMethod]
		public void MenuForSelectedUnit_BuildingButCantCapture_Move()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			_board.AddBuilding(BuildingType.City, _blue, 2, 0);
			var session = SelectAt("Tank", 0, 0, out _);

			Assert.AreEqual(GameSession.ContextMove, session.MenuForSelectedUnit(new Point(2, 0)).Context);
		}

		[TestMethod]
		public void MenuForSelectedUnit_EnemyInReach_DirectAttack()
		{
			_board.AddUnit("Infantry", _blue, 3, 0);
			var session = SelectAt("Infantry", 0, 0, out _);

			var menu = session.MenuForSelectedUnit(new Point(3, 0));

			Assert.AreEqual(GameSession.ContextDirectAttack, menu.Context);
			CollectionAssert.AreEqual(new[] { GameSession.ActionAttack, GameSession.ActionCancel }, menu.Actions.ToArray());
		}

		[TestMethod]
		public void MenuForSelectedUnit_EnemyInIndirectRange_DistanceAttack()
		{
			_board.AddUnit("Infantry", _blue, 2, 0);
			var session = SelectAt("Artillery", 0, 0, out _);

			Assert.AreEqual(GameSession.ContextDistanceAttack, session.MenuForSelectedUnit(new Point(2, 0)).Context);
		}

		[TestMethod]
		public void MenuForSelectedUnit_ItsOwnTile_WaitWithoutAttack()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out _);
			var menu = session.MenuForSelectedUnit(Point.Zero);
			Assert.AreEqual(GameSession.ContextWait, menu.Context);
			CollectionAssert.AreEqual(new[] { GameSession.ActionDefend, GameSession.ActionCancel }, menu.Actions.ToArray());

			_board.AddUnit("Infantry", _blue, 2, 2);
			session = SelectAt("Infantry", 1, 1, out _);
			menu = session.MenuForSelectedUnit(new Point(1, 1));
			CollectionAssert.AreEqual(new[] { GameSession.ActionDefend, GameSession.ActionCancel }, menu.Actions.ToArray(), "the player clicks the enemy to attack it (#112)");
		}

		[TestMethod]
		public void MenuForSelectedUnit_ItsOwnTileOnAnEnemyBuilding_Capture()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			_board.AddBuilding(BuildingType.City, null, 0, 0);
			var session = SelectAt("Infantry", 0, 0, out _);

			var menu = session.MenuForSelectedUnit(Point.Zero);

			Assert.AreEqual(GameSession.ContextCapture, menu.Context);
			CollectionAssert.AreEqual(new[] { GameSession.ActionCapture, GameSession.ActionDefend, GameSession.ActionCancel }, menu.Actions.ToArray());
		}

		[TestMethod]
		public void MenuForSelectedUnit_SameTypeFriend_Merge()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			_board.AddUnit("Infantry", _red, 1, 0).Life = 50;
			_board.AddUnit("Tank", _red, 0, 1).Life = 50;
			var session = SelectAt("Infantry", 0, 0, out _);

			Assert.AreEqual(GameSession.ContextMerge, session.MenuForSelectedUnit(new Point(1, 0)).Context);
			Assert.IsNull(session.MenuForSelectedUnit(new Point(0, 1)), "a different type of friend");
		}

		[TestMethod]
		public void MenuForSelectedUnit_OutOfReach_IsNull()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out var unit);

			Assert.IsNull(session.MenuForSelectedUnit(new Point(6, 6)));
			unit.Moved = true;
			Assert.IsNull(session.MenuForSelectedUnit(new Point(1, 0)), "already moved");
		}

		[TestMethod]
		public void MenuForSelectedUnit_NothingSelected_IsNull()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);

			Assert.IsNull(_board.Session().MenuForSelectedUnit(Point.Zero));
		}

		// ----- Context menus without a selection

		[TestMethod]
		public void MenuForTile_OwnFactory_BuildMenuWithPrices()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			_board.AddBuilding(BuildingType.Factory, _red, 2, 2);
			var session = _board.Session();

			var menu = session.MenuForTile(new Point(2, 2));

			Assert.AreEqual(GameSession.ContextBuild, menu.Context);
			Assert.AreEqual(16, menu.Actions.Count, "15 units and Cancel");
			Assert.AreEqual(GameSession.ActionCancel, menu.Actions.Last());
			Assert.AreEqual(1500, menu.Prices["Infantry"]);
		}

		/// <summary>A unit that can't stand there would be stuck, and used to crash the game (#173).</summary>
		[TestMethod]
		[DataRow(BuildingType.Factory, "Mountain", "Infantry,Mech,Cruise Missile")]
		[DataRow(BuildingType.Port, "Beach", "Lander,Gunboat")]
		public void MenuForTile_OffersOnlyUnitsThatCanStandThere(BuildingType type, string terrain, string units)
		{
			_red.Money = 100000;
			_board.AddBuilding(type, _red, 2, 2);
			_board.Set(2, 2, terrain);

			var menu = _board.Session().MenuForTile(new Point(2, 2));

			Assert.AreEqual(GameSession.ContextBuild, menu.Context);
			CollectionAssert.AreEquivalent(units.Split(',').Append(GameSession.ActionCancel).ToArray(), menu.Actions.ToArray());
		}

		[TestMethod]
		public void MenuForTile_APortOnPlains_EndTurn()
		{
			_board.AddBuilding(BuildingType.Port, _red, 2, 2);
			_board.Set(2, 2, "Plains");

			Assert.AreEqual(GameSession.ContextEndTurn, _board.Session().MenuForTile(new Point(2, 2)).Context, "it can't make ships there");
		}

		[TestMethod]
		public void MenuForTile_OwnCity_EndTurn()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			_board.AddBuilding(BuildingType.City, _red, 2, 2);
			var session = _board.Session();

			var menu = session.MenuForTile(new Point(2, 2));

			Assert.AreEqual(GameSession.ContextEndTurn, menu.Context);
			CollectionAssert.AreEqual(new[] { GameSession.ActionEndTurn }, menu.Actions.ToArray());
		}

		[TestMethod]
		public void MenuForTile_ElsewhereOrEnemyFactory_EndTurn()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			_board.AddBuilding(BuildingType.Factory, _blue, 2, 2);
			var session = _board.Session();

			Assert.AreEqual(GameSession.ContextEndTurn, session.MenuForTile(new Point(5, 5)).Context);
			Assert.AreEqual(GameSession.ContextEndTurn, session.MenuForTile(new Point(2, 2)).Context);
		}

		[TestMethod]
		public void MenuForTile_WithASelection_DeselectsInstead()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out _);

			Assert.IsNull(session.MenuForTile(new Point(7, 7)));
			Assert.IsNull(session.SelectedUnit);
		}

		// ----- Carrying out choices

		[TestMethod]
		public void Execute_Build_PaysAndPlacesAMovedUnit()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			_board.AddBuilding(BuildingType.Factory, _red, 2, 2);
			var session = _board.Session();
			_red.Money = 2000;

			session.Execute(GameSession.ContextBuild, "Infantry", new Point(2, 2));

			var built = session.UnitAt(new Point(2, 2));
			Assert.IsNotNull(built);
			Assert.AreEqual("Infantry", built.Type);
			Assert.IsTrue(built.Moved);
			Assert.AreEqual(500, _red.Money);
		}

		[TestMethod]
		public void MenuForTileAndBuild_UseTheGamesCatalogue()
		{
			var board = new Board(9, 9, _red, _blue) { Catalog = TestData.CatalogWithPrice("Infantry", 900) };
			board.AddUnit("Infantry", _blue, 8, 8);
			board.AddBuilding(BuildingType.Factory, _red, 2, 2);
			var session = board.Session();
			_red.Money = 2000;

			Assert.AreEqual(900, session.MenuForTile(new Point(2, 2)).Prices["Infantry"]);
			session.Execute(GameSession.ContextBuild, "Infantry", new Point(2, 2));

			Assert.AreEqual("Infantry", session.UnitAt(new Point(2, 2)).Type);
			Assert.AreEqual(1100, _red.Money);
		}

		[TestMethod]
		public void Execute_Build_CancelOrTooExpensive_BuildsNothing()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			_board.AddBuilding(BuildingType.Factory, _red, 2, 2);
			var session = _board.Session();
			_red.Money = 2000;

			session.Execute(GameSession.ContextBuild, GameSession.ActionCancel, new Point(2, 2));
			session.Execute(GameSession.ContextBuild, "War Tank", new Point(2, 2));

			Assert.IsNull(session.UnitAt(new Point(2, 2)));
			Assert.AreEqual(2000, _red.Money);
		}

		[TestMethod]
		public void Execute_Move()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out var unit);

			session.Execute(GameSession.ContextMove, GameSession.ActionMove, new Point(2, 1));

			Assert.AreEqual(new Point(2, 1), unit.Position);
			Assert.IsTrue(unit.Moved);
			Assert.IsNull(session.SelectedUnit);
			Assert.AreEqual(0, Count(session.AvailableMoves));
		}

		[TestMethod]
		public void Execute_DirectAttack_MovesNextToTheEnemyThenAttacks()
		{
			var enemy = _board.AddUnit("Infantry", _blue, 3, 0);
			var session = SelectAt("Infantry", 0, 0, out var unit);
			session.UpdateMovePath(new Point(3, 0));

			session.Execute(GameSession.ContextDirectAttack, GameSession.ActionAttack, new Point(3, 0));

			Assert.AreEqual(new Point(2, 0), unit.Position);
			Assert.AreEqual(51, enemy.Life, "55 cut by the plains' defence star (#85): 49.5");
			Assert.AreEqual(71, unit.Life, "counterattack at 6 hit points, on plains: 55 × 0.6 × 0.9 = 29.7");
			Assert.IsTrue(unit.Moved);
			Assert.IsNull(session.SelectedUnit);
		}

		[TestMethod]
		public void Execute_DistanceAttack_RemovesDestroyedUnits()
		{
			var enemy = _board.AddUnit("Infantry", _blue, 2, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			enemy.Life = 50;
			var session = SelectAt("Artillery", 0, 0, out var artillery);

			session.Execute(GameSession.ContextDistanceAttack, GameSession.ActionAttack, new Point(2, 0));

			Assert.AreEqual(Point.Zero, artillery.Position);
			Assert.IsFalse(session.Units.Contains(enemy));
			Assert.IsTrue(artillery.Moved);
		}

		[TestMethod]
		public void Execute_Attack_LosingTheUnitInTheCounterattack_RemovesIt()
		{
			var enemy = _board.AddUnit("Tank", _blue, 1, 0);
			var session = SelectAt("Infantry", 0, 0, out var infantry);
			infantry.Life = 5;

			session.Execute(GameSession.ContextWait, GameSession.ActionAttack, new Point(1, 0));

			Assert.IsFalse(session.Units.Contains(infantry));
			Assert.IsTrue(session.Units.Contains(enemy));
		}

		[TestMethod]
		public void Execute_AttackOnAnEmptyTile_JustEndsTheUnitsTurn()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out var unit);

			session.Execute(GameSession.ContextWait, GameSession.ActionAttack, new Point(1, 0));

			Assert.IsTrue(unit.Moved);
			Assert.AreEqual(100, unit.Life);
		}

		[TestMethod]
		public void Execute_Capture()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var city = _board.AddBuilding(BuildingType.City, _blue, 2, 0);
			var session = SelectAt("Infantry", 0, 0, out var unit);

			session.Execute(GameSession.ContextCapture, GameSession.ActionCapture, new Point(2, 0));

			Assert.AreEqual(new Point(2, 0), unit.Position);
			Assert.IsNull(city.Player, "an enemy building turns neutral (#77)");
			Assert.IsTrue(city.Neutralized);
			Assert.IsTrue(unit.Moved);
			Assert.IsNull(session.SelectedUnit);
		}

		[TestMethod]
		public void Execute_Defend()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out var unit);

			session.Execute(GameSession.ContextWait, GameSession.ActionDefend, Point.Zero);

			Assert.IsTrue(unit.Moved);
			Assert.IsTrue(unit.Defending);
			Assert.AreEqual(Point.Zero, unit.Position);
			Assert.IsNull(session.SelectedUnit);
		}

		[TestMethod]
		public void Execute_MoveAndDefend()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out var unit);

			session.Execute(GameSession.ContextMove, GameSession.ActionMoveDefend, new Point(2, 1));

			Assert.AreEqual(new Point(2, 1), unit.Position);
			Assert.IsTrue(unit.Moved);
			Assert.IsTrue(unit.Defending);
			Assert.IsNull(session.SelectedUnit);
		}

		[TestMethod]
		public void Execute_Move_DoesntDefend()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out var unit);

			session.Execute(GameSession.ContextMove, GameSession.ActionMove, new Point(2, 1));

			Assert.IsFalse(unit.Defending);
		}

		[TestMethod]
		public void Execute_EndTurn()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = _board.Session();

			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);

			Assert.AreEqual(2, session.CurrentPlayerNumber);
		}

		[TestMethod]
		public void Execute_Cancel_ChangesNothing()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out var unit);

			session.Execute(GameSession.ContextMove, GameSession.ActionCancel, new Point(1, 0));

			Assert.AreSame(unit, session.SelectedUnit);
			Assert.IsFalse(unit.Moved);
		}

		// ----- Move path preview

		[TestMethod]
		public void UpdateMovePath_FindsAPathToTheCursor()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out _);

			session.UpdateMovePath(new Point(2, 0));

			Assert.AreEqual(new Point(2, 0), session.MovePath.Last().Position);
			Assert.AreEqual(2, session.MovePath.Count);
		}

		[TestMethod]
		public void UpdateMovePath_ExtendsThePathAsTheCursorMoves()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out _);

			session.UpdateMovePath(new Point(1, 0));
			session.UpdateMovePath(new Point(1, 1));
			session.UpdateMovePath(new Point(1, 2));

			CollectionAssert.AreEqual(
				new[] { new Point(1, 0), new Point(1, 1), new Point(1, 2) },
				session.MovePath.Select(n => n.Position).ToArray());
		}

		[TestMethod]
		public void UpdateMovePath_GoingBackOverThePath_ShortensIt()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out _);

			session.UpdateMovePath(new Point(1, 0));
			session.UpdateMovePath(new Point(2, 0));
			session.UpdateMovePath(new Point(1, 0));

			CollectionAssert.AreEqual(new[] { new Point(1, 0) }, session.MovePath.Select(n => n.Position).ToArray());

			session.UpdateMovePath(Point.Zero);
			Assert.IsTrue(session.MovePath == null || session.MovePath.Count == 0, "back to the start");
		}

		[TestMethod]
		public void UpdateMovePath_TooFar_FindsTheDirectPathInstead()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out _);

			// Wander away, then point somewhere the wandering path can't reach in time.
			session.UpdateMovePath(new Point(0, 1));
			session.UpdateMovePath(new Point(1, 1));
			session.UpdateMovePath(new Point(3, 0));

			Assert.AreEqual(new Point(3, 0), session.MovePath.Last().Position);
			Assert.IsTrue(session.MovePath.Last().DistanceTraveled <= 3);
		}

		[TestMethod]
		public void UpdateMovePath_OutOfReach_NoPath()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out _);

			session.UpdateMovePath(new Point(6, 6));

			Assert.IsNull(session.MovePath);
		}

		[TestMethod]
		public void UpdateMovePath_ToAnEnemyOnlyReachedThroughAFriend_KeepsTheCosts()
		{
			// A corridor: no path avoids the friend, so the one through it is kept (#132).
			var board = new Board(3, 1, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Tank", _red, 1, 0);
			board.AddUnit("Infantry", _blue, 2, 0);
			var session = board.Session();
			session.Select(unit);

			session.UpdateMovePath(new Point(1, 0));
			session.UpdateMovePath(new Point(2, 0));

			CollectionAssert.AreEqual(new[] { new Point(1, 0), new Point(2, 0) }, session.MovePath.Select(n => n.Position).ToArray());
			CollectionAssert.AreEqual(new[] { 1f, 2f }, session.MovePath.Select(n => n.DistanceTraveled).ToArray());
		}

		[TestMethod]
		public void UpdateMovePath_WithoutASelection_DoesNothing()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = _board.Session();

			session.UpdateMovePath(new Point(1, 0));

			Assert.IsNull(session.MovePath);
		}

		[TestMethod]
		public void UpdateMovePath_ToAnEnemyNextToTheReachableArea_EndsOnTheEnemy()
		{
			_board.AddUnit("Infantry", _blue, 4, 0);
			var session = SelectAt("Infantry", 0, 0, out _);

			session.UpdateMovePath(new Point(4, 0));

			Assert.AreEqual(new Point(4, 0), session.MovePath.Last().Position);
			Assert.IsTrue(session.MovePath.Last().Occupied);
		}

		[TestMethod]
		public void UpdateMovePath_PastAFriend_GoesAroundToReachAnEnemy()
		{
			var board = new Board(9, 9, _red, _blue);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Tank", _red, 1, 0);
			board.AddUnit("Infantry", _blue, 2, 0);
			var session = board.Session();
			session.Select(unit);

			session.UpdateMovePath(new Point(1, 0));
			session.UpdateMovePath(new Point(2, 0));

			Assert.IsNotNull(session.MovePath);
			Assert.AreEqual(new Point(2, 0), session.MovePath.Last().Position);
			Assert.AreEqual(new Point(2, 1), session.MovePath[^2].Position, "a free tile, not the friend's (#110)");
		}

		[TestMethod]
		public void UpdateMovePath_AfterSelectingAgain_StartsAFreshPreview()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out var unit);
			session.UpdateMovePath(new Point(2, 0));

			session.ClearSelection();
			Assert.IsNull(session.MovePath);
			session.Select(unit);
			session.UpdateMovePath(new Point(2, 0));

			Assert.AreEqual(new Point(2, 0), session.MovePath.Last().Position, "the cursor didn't move, but the selection is new");
		}

		[TestMethod]
		public void UpdateMovePath_ThroughAFriend_ToAFreeTile_KeepsGoing()
		{
			_board.AddUnit("Tank", _red, 1, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = SelectAt("Infantry", 0, 0, out _);

			session.UpdateMovePath(new Point(1, 0));
			session.UpdateMovePath(new Point(2, 0));

			CollectionAssert.AreEqual(new[] { new Point(1, 0), new Point(2, 0) }, session.MovePath.Select(n => n.Position).ToArray());
			CollectionAssert.AreEqual(new[] { 1f, 2f }, session.MovePath.Select(n => n.DistanceTraveled).ToArray());
		}

		[TestMethod]
		public void UpdateMovePath_AfterPointingAtAnEnemy_StartsAgainFromTheUnit()
		{
			_board.AddUnit("Infantry", _blue, 2, 0);
			var session = SelectAt("Infantry", 0, 0, out _);

			session.UpdateMovePath(new Point(2, 0));
			Assert.IsTrue(session.MovePath.Last().Occupied);

			session.UpdateMovePath(new Point(2, 1));

			Assert.AreEqual(new Point(2, 1), session.MovePath.Last().Position);
			Assert.AreEqual(3f, session.MovePath.Last().DistanceTraveled);
			Assert.IsFalse(session.MovePath.Any(n => n.Occupied), "no path goes on past an enemy");
		}

		[TestMethod]
		public void UpdateMovePath_OutOfMovement_ThenOntoAnEnemy_PlansAPathItCanAfford()
		{
			_board.AddUnit("Infantry", _blue, 3, 0);
			var session = SelectAt("Infantry", 0, 0, out _);

			// Wander for 2 of the 3 tiles: the enemy is then 3 tiles further.
			session.UpdateMovePath(new Point(0, 1));
			session.UpdateMovePath(new Point(1, 1));
			session.UpdateMovePath(new Point(3, 0));

			CollectionAssert.AreEqual(
				new[] { new Point(1, 0), new Point(2, 0), new Point(3, 0) },
				session.MovePath.Select(n => n.Position).ToArray());
			Assert.AreEqual(new Point(2, 0), session.TileToAttackFrom(new Point(3, 0)));
		}

		// ----- Turns

		[TestMethod]
		public void EndTurn_PassesToTheNextPlayerAndCountsDays()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = _board.Session();

			session.EndTurn();
			Assert.AreEqual(2, session.CurrentPlayerNumber);
			Assert.AreEqual(1, session.Turn);

			session.EndTurn();
			Assert.AreEqual(1, session.CurrentPlayerNumber);
			Assert.AreEqual(2, session.Turn);
		}

		[TestMethod]
		public void EndTurn_ReadiesUnitsPaysIncomeAndHealsOnOwnBuildings()
		{
			var healing = _board.AddUnit("Infantry", _blue, 8, 8);
			var outside = _board.AddUnit("Infantry", _blue, 7, 7);
			_board.AddUnit("Infantry", _red, 0, 0);
			_board.AddBuilding(BuildingType.City, _blue, 8, 8);
			var session = _board.Session();
			healing.Life = 50;
			healing.Moved = true;
			outside.Life = 50;

			session.EndTurn();

			Assert.AreEqual(70, healing.Life);
			Assert.AreEqual(50, outside.Life);
			Assert.IsFalse(healing.Moved);
			Assert.AreEqual(700, _blue.Money, "1000 income, less 300 for 20 life of a 1500 Infantry (#208)");
		}

		[TestMethod]
		public void EndTurn_ShipsOnlyHealInPorts()
		{
			var board = new Board(3, 1, _red, _blue);
			board.Set(1, 0, "Sea").Set(2, 0, "Sea");
			board.AddUnit("Infantry", _red, 0, 0);
			var inCity = board.AddUnit("Cruiser", _blue, 1, 0);
			var inPort = board.AddUnit("Cruiser", _blue, 2, 0);
			board.AddBuilding(BuildingType.City, _blue, 1, 0);
			board.AddBuilding(BuildingType.Port, _blue, 2, 0);
			var session = board.Session();
			inCity.Life = 50;
			inPort.Life = 50;
			_blue.Money = 10000; // enough for both repairs

			session.EndTurn();

			Assert.AreEqual(50, inCity.Life);
			Assert.AreEqual(70, inPort.Life);
		}

		[TestMethod]
		public void EndTurn_PaysForRepairsOutOfTheIncome_InTheUnitsOrder_WhileTheMoneyLasts()
		{
			_board.AddUnit("Infantry", _red, 0, 0); // an enemy, so that the game goes on
			var first = _board.AddUnit("Tank", _blue, 4, 4);
			var second = _board.AddUnit("Tank", _blue, 5, 4);
			_board.AddBuilding(BuildingType.City, _blue, 4, 4);
			_board.AddBuilding(BuildingType.City, _blue, 5, 4);
			var session = _board.Session();
			first.Life = 50;
			second.Life = 50;

			session.EndTurn();

			Assert.AreEqual(70, first.Life, "20 life of a 7000 Tank: 1400 of the 2000 income");
			Assert.AreEqual(50, second.Life, "10 life would cost 700, and 600 are left");
			Assert.AreEqual(600, _blue.Money);
		}

		[TestMethod]
		public void EndTurn_ResupplyStaysFree_WhenThereIsNoMoneyForARepair()
		{
			_board.AddUnit("Infantry", _red, 0, 0); // an enemy, so that the game goes on
			var warTank = _board.AddUnit("War Tank", _blue, 4, 4);
			_board.AddBuilding(BuildingType.City, _blue, 4, 4);
			var session = _board.Session();
			warTank.Life = 50;
			UseAShot(warTank);

			session.EndTurn();

			Assert.AreEqual(50, warTank.Life, "10 life of a 16000 War Tank would cost 1600 of the 1000 income");
			Assert.AreEqual(warTank.Definition.Ammo, warTank.Ammo);
			Assert.AreEqual(1000, _blue.Money);
		}

		/// <summary>Leaves a unit with one main weapon shot used, as after an attack.</summary>
		private static void UseAShot(Unit unit) =>
			unit.Restore(unit.Life, unit.Ammo - 1, unit.Gas, unit.Moved, unit.Defending);

		[TestMethod]
		public void EndTurn_ResuppliesOnOwnBuildingsOnly_EvenAtFullLife()
		{
			_board.AddUnit("Tank", _red, 4, 4); // an enemy, so that the game goes on
			var onOwn = _board.AddUnit("Tank", _blue, 4, 3);
			var onEnemy = _board.AddUnit("Tank", _blue, 3, 4);
			var onNeutral = _board.AddUnit("Tank", _blue, 5, 4);
			var outside = _board.AddUnit("Tank", _blue, 4, 5);
			_board.AddBuilding(BuildingType.City, _blue, 4, 3);
			_board.AddBuilding(BuildingType.City, _red, 3, 4);
			_board.AddBuilding(BuildingType.City, null, 5, 4);
			var session = _board.Session();
			foreach (var tank in new[] { onOwn, onEnemy, onNeutral, outside })
				UseAShot(tank);

			session.EndTurn();

			Assert.AreEqual(6, onOwn.Ammo);
			Assert.AreEqual(100, onOwn.Life);
			Assert.AreEqual(5, onEnemy.Ammo);
			Assert.AreEqual(5, onNeutral.Ammo);
			Assert.AreEqual(5, outside.Ammo);
		}

		[TestMethod]
		public void EndTurn_ResuppliesOnlyThePlayerWhoseTurnStarts()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			_board.AddUnit("Tank", _blue, 1, 0); // an enemy, so that the game goes on
			_board.AddBuilding(BuildingType.City, _red, 0, 0);
			var session = _board.Session();
			UseAShot(tank);

			session.EndTurn();
			Assert.AreEqual(5, tank.Ammo, "blue's turn");

			session.EndTurn();
			Assert.AreEqual(6, tank.Ammo, "red's turn again");
		}

		[TestMethod]
		public void EndTurn_ShipsOnlyResupplyInPorts()
		{
			var board = new Board(3, 1, _red, _blue);
			board.Set(0, 0, "Sea").Set(1, 0, "Sea").Set(2, 0, "Sea");
			var inCity = board.AddUnit("Submarine", _blue, 0, 0);
			board.AddUnit("Submarine", _red, 1, 0); // an enemy, so that the game goes on
			var inPort = board.AddUnit("Submarine", _blue, 2, 0);
			board.AddBuilding(BuildingType.City, _blue, 0, 0);
			board.AddBuilding(BuildingType.Port, _blue, 2, 0);
			var session = board.Session();
			UseAShot(inCity);
			UseAShot(inPort);

			session.EndTurn();

			Assert.AreEqual(5, inCity.Ammo);
			Assert.AreEqual(6, inPort.Ammo);
		}

		[TestMethod]
		public void EndTurn_ARigResuppliesTheUnitsNextToIt_WhenItsPlayersTurnStarts()
		{
			_board.AddUnit("Rig", _red, 1, 1);
			var nextTo = _board.AddUnit("Tank", _red, 1, 2);
			var diagonal = _board.AddUnit("Tank", _red, 2, 2);
			var enemy = _board.AddUnit("Tank", _blue, 1, 3);
			var session = _board.Session();
			UseAShot(nextTo);
			UseAShot(enemy);
			UseAShot(diagonal);

			session.EndTurn();
			Assert.AreEqual(5, nextTo.Ammo, "blue's turn");

			session.EndTurn();
			Assert.AreEqual(6, nextTo.Ammo, "red's turn again");
			Assert.AreEqual(5, diagonal.Ammo, "diagonals don't count");
			Assert.AreEqual(5, enemy.Ammo, "the Rig isn't blue's");
		}

		[TestMethod]
		public void EndTurn_ACarrierResuppliesTheUnitsAboard_WhenItsPlayersTurnStarts()
		{
			_board.AddUnit("Tank", _blue, 1, 0); // an enemy, so that the game goes on
			var lander = _board.AddUnit("Lander", _red, 0, 0);
			var aboard = _board.Catalog.Create("Tank", _red, lander.Position);
			var session = _board.Session();
			UseAShot(aboard);
			aboard.Board(lander);

			session.EndTurn();
			Assert.AreEqual(5, aboard.Ammo, "blue's turn");

			session.EndTurn();
			Assert.AreEqual(6, aboard.Ammo, "red's turn again");
		}

		[TestMethod]
		public void EndTurn_TheInformationBoxShowsTheRefilledAmmo()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			_board.AddUnit("Tank", _blue, 1, 0); // an enemy, so that the game goes on
			_board.AddBuilding(BuildingType.Factory, _red, 0, 0);
			var session = _board.Session();
			UseAShot(tank);
			Assert.AreEqual("Tank gun (5), Machine gun", UnitDetails.Lines(tank)[2]);

			session.EndTurn();
			session.EndTurn();

			Assert.AreEqual("Tank gun (6), Machine gun", UnitDetails.Lines(tank)[2]);
		}

		[TestMethod]
		public void EndTurn_TheNeutralMarkStaysUntilTheCapturerPlaysAgain()
		{
			_board.AddUnit("Infantry", _blue, 8, 8);
			var city = _board.AddBuilding(BuildingType.City, _blue, 4, 4);
			var capturer = _board.AddUnit("Infantry", _red, 4, 4);
			var session = _board.Session();
			capturer.Capture(city);

			session.EndTurn();
			Assert.AreEqual(2, session.CurrentPlayerNumber);
			Assert.IsTrue(city.Neutralized, "blue sees it during their turn");

			session.EndTurn();
			Assert.AreEqual(1, session.CurrentPlayerNumber);
			Assert.IsFalse(city.Neutralized);
		}

		[TestMethod]
		public void EndTurn_SkipsDefeatedPlayers()
		{
			var green = new Player(3, 3);
			var board = new Board(5, 5, _red, _blue, green);
			board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Infantry", green, 4, 4);
			var session = board.Session();
			_blue.Defeat("test");

			session.EndTurn();

			Assert.AreEqual(3, session.CurrentPlayerNumber);
		}

		[TestMethod]
		public void EndTurn_AIPlaysItsTurnStraightAway()
		{
			var ai = new PlayerAI(2, 2);
			var board = new Board(9, 9, _red, ai);
			board.AddUnit("Infantry", _red, 0, 0);
			var aiUnit = board.AddUnit("Infantry", ai, 8, 8);
			var session = board.Session();

			session.EndTurn();

			Assert.AreEqual(1, session.CurrentPlayerNumber, "back to the human player");
			Assert.AreEqual(2, session.Turn);
			Assert.IsTrue(aiUnit.Moved, "the AI unit acted");
		}

		[TestMethod]
		public void EndTurn_StopsWhenTheAIWins()
		{
			var ai = new PlayerAI(2, 2);
			var board = new Board(3, 1, _red, ai);
			var victim = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Artillery", ai, 2, 0);
			var session = board.Session();
			victim.Life = 10;

			session.EndTurn();

			Assert.IsTrue(session.IsGameOver);
			Assert.AreEqual(2, session.CurrentPlayerNumber);
			Assert.IsTrue(session.GameOverMessage.StartsWith("Player 2 wins on day 1!"), session.GameOverMessage);
		}

		[TestMethod]
		public void EndTurn_AfterTheGameEnds_DoesNothing()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			var session = _board.Session();
			Assert.IsTrue(session.CheckForGameOver());

			session.EndTurn();

			Assert.AreEqual(1, session.CurrentPlayerNumber);
		}

		// ----- The AI's turn, step by step (#22)

		[TestMethod]
		public void Execute_EndTurn_ToAnAI_LeavesItsTurnToPlay()
		{
			var ai = new PlayerAI(2, 2);
			var board = new Board(9, 9, _red, ai);
			board.AddUnit("Infantry", _red, 0, 0);
			var aiUnit = board.AddUnit("Tank", ai, 8, 8);
			var session = board.Session();
			Assert.IsFalse(session.IsAITurn, "player 1 is human");

			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);

			Assert.AreEqual(2, session.CurrentPlayerNumber);
			Assert.IsTrue(session.IsAITurn);
			Assert.IsFalse(aiUnit.Moved, "nothing played yet");
		}

		[TestMethod]
		public void PlayAIStep_PlaysOneUnitAtATime_ThenBuysAndPassesTheTurn()
		{
			var ai = new PlayerAI(2, 2, 5000);
			var board = new Board(9, 9, _red, ai);
			// Outnumbered on land, so the AI buys a unit.
			board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Infantry", _red, 0, 1);
			board.AddUnit("Infantry", _red, 0, 2);
			var first = board.AddUnit("Tank", ai, 8, 0);
			var second = board.AddUnit("Tank", ai, 8, 4);
			board.AddBuilding(BuildingType.Factory, ai, 8, 8);
			var session = board.Session();
			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);

			var step = session.PlayAIStep();
			Assert.AreSame(first, step.Unit);
			Assert.AreEqual(new Point(8, 0), step.From);
			Assert.IsFalse(second.Moved);
			Assert.AreEqual(2, session.CurrentPlayerNumber);

			Assert.AreSame(second, session.PlayAIStep().Unit);
			Assert.AreEqual(2, session.CurrentPlayerNumber, "the purchases are still to come");
			Assert.AreEqual(2, board.Units.Count(u => u.Player == ai));

			Assert.IsNull(session.PlayAIStep(), "no unit played: the AI bought and passed");
			Assert.AreEqual(3, board.Units.Count(u => u.Player == ai), "bought a unit");
			Assert.AreEqual(1, session.CurrentPlayerNumber);
			Assert.AreEqual(2, session.Turn);
			Assert.IsFalse(session.IsAITurn);
		}

		[TestMethod]
		public void PlayAIStep_OnAHumansTurn_DoesNothing()
		{
			var ai = new PlayerAI(2, 2);
			var board = new Board(9, 9, _red, ai);
			var unit = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Tank", ai, 8, 8);
			var session = board.Session();

			Assert.IsNull(session.PlayAIStep());
			session.FinishAITurns();

			Assert.AreEqual(1, session.CurrentPlayerNumber);
			Assert.IsFalse(unit.Moved);
		}

		[TestMethod]
		public void PlayAIStep_StopsAsSoonAsTheGameIsOver()
		{
			var ai = new PlayerAI(2, 2);
			var board = new Board(9, 9, _red, ai);
			var victim = board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Artillery", ai, 2, 0);
			var waiting = board.AddUnit("Tank", ai, 8, 8);
			var session = board.Session();
			victim.Life = 10;
			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);

			session.PlayAIStep();

			Assert.IsTrue(session.IsGameOver);
			Assert.IsFalse(session.IsAITurn);
			Assert.IsNull(session.PlayAIStep());
			Assert.IsFalse(waiting.Moved, "no unit plays after the game ends");
		}

		[TestMethod]
		public void PlayAIStep_AfterOneAI_TheNextAIPlays()
		{
			var second = new PlayerAI(2, 2);
			var third = new PlayerAI(3, 3);
			var board = new Board(9, 9, _red, second, third);
			board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Tank", second, 8, 0);
			var thirdUnit = board.AddUnit("Tank", third, 8, 8);
			var session = board.Session();
			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);

			session.PlayAIStep();
			Assert.IsNull(session.PlayAIStep());

			Assert.AreEqual(3, session.CurrentPlayerNumber);
			Assert.IsTrue(session.IsAITurn);
			Assert.AreSame(thirdUnit, session.PlayAIStep().Unit);
		}

		[TestMethod]
		public void FinishAITurns_PlaysEveryAIUntilAHumansTurn()
		{
			var second = new PlayerAI(2, 2);
			var third = new PlayerAI(3, 3);
			var board = new Board(9, 9, _red, second, third);
			board.AddUnit("Infantry", _red, 0, 0);
			var secondUnit = board.AddUnit("Tank", second, 8, 0);
			var thirdUnit = board.AddUnit("Tank", third, 8, 8);
			var session = board.Session();
			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);
			session.PlayAIStep();

			session.FinishAITurns();

			Assert.AreEqual(1, session.CurrentPlayerNumber);
			Assert.AreEqual(2, session.Turn);
			Assert.IsTrue(secondUnit.Moved);
			Assert.IsTrue(thirdUnit.Moved);
			Assert.IsFalse(session.IsAITurn);
		}

		// ----- End of the game

		[TestMethod]
		public void CheckForGameOver_BothPlayersCanFight_ContinuesTheGame()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);

			Assert.IsFalse(_board.Session().CheckForGameOver());
		}

		[TestMethod]
		public void CheckForGameOver_PlayerWithoutUnitsOrFactory_Loses()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			_board.AddBuilding(BuildingType.City, _blue, 8, 8);
			var session = _board.Session();

			Assert.IsTrue(session.CheckForGameOver());
			Assert.IsTrue(session.IsGameOver);
			Assert.AreEqual("Player 1 wins on day 1!\nPlayer 2 has no units and no factory to build more.", session.GameOverMessage);
			Assert.IsNull(_board.Buildings[8, 8].Player, "the loser's buildings become neutral");
		}

		[TestMethod]
		public void CheckForGameOver_PlayerWithAFactory_StaysIn()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			_board.AddBuilding(BuildingType.Factory, _blue, 8, 8);

			Assert.IsFalse(_board.Session().CheckForGameOver());
		}

		[TestMethod]
		public void CheckForGameOver_HeadquartersCaptured()
		{
			_board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			var hq = _board.AddBuilding(BuildingType.Headquarter, _blue, 4, 4);
			var capturer = _board.AddUnit("Infantry", _red, 4, 4);
			var session = _board.Session();

			capturer.Capture(hq);
			Assert.IsFalse(session.CheckForGameOver(), "neutral: Blue can still win it back (#77)");
			capturer.Capture(hq);

			Assert.IsTrue(session.CheckForGameOver());
			Assert.AreEqual("Player 1 wins on day 1!\nPlayer 1 captured Player 2's HQ.", session.GameOverMessage);
			Assert.AreEqual(0, _blue.Units.Count, "the loser's units are removed");
			Assert.IsFalse(session.Units.Any(u => u.Player == _blue));
		}

		[TestMethod]
		public void CheckForGameOver_OnlyAIsLeft_Defeat()
		{
			var ai1 = new PlayerAI(2, 2);
			var ai2 = new PlayerAI(3, 3);
			var board = new Board(5, 5, _red, ai1, ai2);
			board.AddUnit("Infantry", ai1, 3, 3);
			board.AddUnit("Infantry", ai2, 4, 4);
			var session = board.Session();

			Assert.IsTrue(session.CheckForGameOver());
			Assert.IsTrue(session.GameOverMessage.StartsWith("You were defeated on day 1."), session.GameOverMessage);
		}

		[TestMethod]
		public void CheckForGameOver_NobodyLeft_Draw()
		{
			var session = _board.Session();

			Assert.IsTrue(session.CheckForGameOver());
			Assert.IsTrue(session.GameOverMessage.StartsWith("Draw on day 1."), session.GameOverMessage);
		}

		[TestMethod]
		public void CheckForGameOver_ThreePlayers_RemovesTheLoserAndContinues()
		{
			var green = new Player(3, 3);
			var board = new Board(5, 5, _red, _blue, green);
			board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Infantry", _blue, 1, 1);
			var loser = board.AddUnit("Infantry", green, 2, 2);
			var city = board.AddBuilding(BuildingType.City, green, 2, 2);
			var hq = board.AddBuilding(BuildingType.Headquarter, green, 4, 4);
			var capturer = board.AddUnit("Infantry", _red, 4, 4);
			var session = board.Session();

			capturer.Capture(hq);
			capturer.Capture(hq);

			Assert.IsFalse(session.CheckForGameOver());
			Assert.IsTrue(green.Defeated);
			Assert.IsFalse(session.Units.Contains(loser));
			Assert.IsNull(city.Player, "the loser's buildings turn neutral");
		}

		[TestMethod]
		public void CheckForGameOver_ACapturerWhoIsOut_LeavesNoNeutralMark()
		{
			var green = new Player(3, 3);
			var board = new Board(5, 5, _red, _blue, green);
			board.AddUnit("Infantry", _red, 0, 0);
			board.AddUnit("Infantry", _blue, 1, 1);
			var city = board.AddBuilding(BuildingType.City, _blue, 2, 2);
			var capturer = board.AddUnit("Infantry", green, 2, 2);
			var session = board.Session();
			capturer.Capture(city);
			Assert.IsTrue(city.Neutralized);

			capturer.Life = 0;
			capturer.Die();

			Assert.IsFalse(session.CheckForGameOver());
			Assert.IsTrue(green.Defeated);
			Assert.IsFalse(city.Neutralized, "green never plays again to clear it");
			Assert.IsNull(city.Player, "still neutral");
		}

		[TestMethod]
		public void CheckForGameOver_OnceOver_StaysOver()
		{
			var session = _board.Session();
			session.CheckForGameOver();

			Assert.IsTrue(session.CheckForGameOver());
		}
	}
}
