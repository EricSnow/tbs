using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;
using TBS.Tests.Core.Saves;

namespace TBS.Tests.Core
{
	/// <summary>Taking back the last move (#224), on a 9×9 board of plains with red to play.</summary>
	[TestClass]
	public class TakeBackTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1, 50000);
			_blue = new Player(2, 2);
			_board = new Board(9, 9, _red, _blue);
			_board.AddUnit("Infantry", _blue, 8, 8);
		}

		private GameSession Session(bool foggy = false) =>
			new GameSession(_board.Players, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog) { IsFoggy = foggy };

		/// <summary>Selects a unit and carries out an entry of the menu opened on a tile.</summary>
		private static string Order(GameSession session, Unit unit, int x, int y, string action)
		{
			session.Select(unit);
			var menu = session.MenuForSelectedUnit(new Point(x, y));
			CollectionAssert.Contains((System.Collections.ICollection)menu.Actions, action);
			return session.Execute(menu.Context, action, new Point(x, y));
		}

		/// <summary>Checks that an order changes the game, and that taking it back puts everything back.</summary>
		private static void AssertTakenBack(GameSession session, Action order)
		{
			var before = GameDescription.Of(session);
			Assert.IsFalse(session.CanTakeBack, "nothing done yet");

			order();
			Assert.AreNotEqual(before, GameDescription.Of(session));
			Assert.IsTrue(session.CanTakeBack);

			session.TakeBack();
			Assert.AreEqual(before, GameDescription.Of(session));
			Assert.IsNull(session.SelectedUnit);
			Assert.IsFalse(session.CanTakeBack, "only one move, for now");
		}

		[TestMethod]
		public void AMove_IsTakenBack_AndTheUnitCanMoveAgain()
		{
			var tank = _board.AddUnit("Tank", _red, 1, 1);
			var session = Session();

			AssertTakenBack(session, () => Order(session, tank, 3, 1, GameSession.ActionMove));

			Assert.IsTrue(session.CanSelect(tank));
			Order(session, tank, 1, 3, GameSession.ActionMove);
			Assert.AreEqual(new Point(1, 3), tank.Position);
		}

		[TestMethod]
		public void AnAttackThatDestroysAUnit_IsTakenBack()
		{
			var tank = _board.AddUnit("Tank", _red, 1, 1);
			var victim = _board.AddUnit("Infantry", _blue, 3, 1);
			victim.Life = 5;
			var session = Session();

			AssertTakenBack(session, () =>
			{
				Order(session, tank, 3, 1, GameSession.ActionAttack);
				Assert.IsNull(session.UnitAt(new Point(3, 1)), "destroyed");
				Assert.AreEqual(1, tank.Rank, "a veteran (#210)");
			});
			Assert.AreSame(victim, session.UnitAt(new Point(3, 1)));
			Assert.AreEqual(0, tank.Rank, "the rank is taken back too");
		}

		[TestMethod]
		public void TheEndOfAPlayer_IsTakenBack()
		{
			// Blue and green each have one unit and nothing else; red destroys blue's.
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			var green = new Player(3, 3);
			_board = new Board(9, 9, _red, _blue, green);
			_board.AddUnit("Infantry", green, 8, 8);
			_board.AddBuilding(BuildingType.City, _blue, 0, 8);
			var tank = _board.AddUnit("Tank", _red, 1, 1);
			_board.AddUnit("Infantry", _blue, 2, 1).Life = 5;
			var session = Session();

			AssertTakenBack(session, () =>
			{
				Order(session, tank, 2, 1, GameSession.ActionAttack);
				Assert.IsFalse(session.CheckForGameOver());
				Assert.IsTrue(_blue.Defeated);
			});
			Assert.IsFalse(_blue.Defeated);
		}

		[TestMethod]
		[DataRow(BuildingType.City)]
		[DataRow(BuildingType.Headquarter)]
		public void ACapture_IsTakenBack(BuildingType type)
		{
			_board.AddBuilding(type, _blue, 2, 1);
			_board.AddBuilding(BuildingType.Factory, _blue, 7, 7);
			var infantry = _board.AddUnit("Infantry", _red, 1, 1);
			var session = Session();

			AssertTakenBack(session, () => Order(session, infantry, 2, 1, GameSession.ActionCapture));
		}

		[TestMethod]
		public void APurchase_IsTakenBack_WithItsMoney()
		{
			_board.AddBuilding(BuildingType.Factory, _red, 2, 2);
			var session = Session();

			AssertTakenBack(session, () => session.Execute(GameSession.ContextBuild, "Tank", new Point(2, 2)));
		}

		[TestMethod]
		public void BoardingAndDropping_AreTakenBack()
		{
			var rig = _board.AddUnit("Rig", _red, 2, 1);
			var infantry = _board.AddUnit("Infantry", _red, 1, 1);
			var session = Session();
			AssertTakenBack(session, () => Order(session, infantry, 2, 1, GameSession.ActionBoard));

			Order(session, infantry, 2, 1, GameSession.ActionBoard);
			var aboard = GameDescription.Of(session);
			Order(session, rig, 3, 1, GameSession.ActionDrop);
			Assert.AreEqual(0, rig.Cargo.Count);

			session.TakeBack();
			Assert.AreEqual(aboard, GameDescription.Of(session));
			Assert.AreSame(infantry, rig.Cargo[0]);
		}

		[TestMethod]
		public void Merging_IsTakenBack()
		{
			var moving = _board.AddUnit("Tank", _red, 1, 1);
			moving.Life = 40;
			_board.AddUnit("Tank", _red, 2, 1).Life = 30;
			var session = Session();

			AssertTakenBack(session, () => Order(session, moving, 2, 1, GameSession.ActionMerge));
		}

		[TestMethod]
		public void OnlyTheLastMove_IsTakenBack()
		{
			var first = _board.AddUnit("Tank", _red, 1, 1);
			var second = _board.AddUnit("Tank", _red, 5, 5);
			var session = Session();
			Order(session, first, 2, 1, GameSession.ActionMove);
			Order(session, second, 6, 5, GameSession.ActionMove);

			session.TakeBack();
			session.TakeBack();

			Assert.AreEqual(new Point(5, 5), second.Position);
			Assert.AreEqual(new Point(2, 1), first.Position, "the one before stays");
		}

		[TestMethod]
		public void WhatChangesNothing_IsNotAMove()
		{
			var tank = _board.AddUnit("Tank", _red, 1, 1);
			_board.AddBuilding(BuildingType.Factory, _red, 4, 4);
			var session = Session();
			_red.Money = 0;
			Order(session, tank, 2, 1, GameSession.ActionMove);

			session.Execute(GameSession.ContextBuild, "Tank", new Point(4, 4)); // too expensive
			session.Execute(GameSession.ContextBuild, GameSession.ActionCancel, new Point(4, 4));
			session.TakeBack();

			Assert.AreEqual(new Point(1, 1), tank.Position, "the move before is still the last one");
		}

		[TestMethod]
		public void EndingTheTurn_IsFinal_ForBothPlayers()
		{
			var tank = _board.AddUnit("Tank", _red, 1, 1);
			var session = Session();
			Order(session, tank, 2, 1, GameSession.ActionMove);

			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, default);
			Assert.IsFalse(session.CanTakeBack, "blue can't take back red's move");
			session.TakeBack();
			Assert.AreEqual(2, session.CurrentPlayerNumber);
			Assert.AreEqual(new Point(2, 1), tank.Position);

			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, default);
			Assert.IsFalse(session.CanTakeBack, "nor can red, a day later");
		}

		[TestMethod]
		public void AMoveThatEndsTheGame_IsFinal()
		{
			_board.Units[0].Life = 5;
			var tank = _board.AddUnit("Tank", _red, 7, 8);
			var session = Session();
			Order(session, tank, 8, 8, GameSession.ActionAttack);
			Assert.IsTrue(session.CanTakeBack);

			Assert.IsTrue(session.CheckForGameOver());

			Assert.IsFalse(session.CanTakeBack);
		}

		[TestMethod]
		public void InFog_AMoveThatUncoversAnEnemy_IsFinal_AndSoAreTheOnesBefore()
		{
			var scout = _board.AddUnit("Infantry", _red, 1, 1);
			var other = _board.AddUnit("Infantry", _red, 1, 8);
			_board.AddUnit("Tank", _blue, 1 + scout.VisionDistance + 2, 1);
			var session = Session(foggy: true);

			Order(session, other, 1, 7, GameSession.ActionMove);
			Assert.IsTrue(session.CanTakeBack, "it uncovered nothing");
			Order(session, scout, 3, 1, GameSession.ActionMove);

			Assert.IsFalse(session.CanTakeBack);
			session.TakeBack();
			Assert.AreEqual(new Point(3, 1), scout.Position);
			Assert.AreEqual(new Point(1, 7), other.Position);
		}

		[TestMethod]
		public void WithoutFog_TheSameMove_CanBeTakenBack()
		{
			var scout = _board.AddUnit("Infantry", _red, 1, 1);
			_board.AddUnit("Tank", _blue, 1 + scout.VisionDistance + 2, 1);
			var session = Session();

			AssertTakenBack(session, () => Order(session, scout, 3, 1, GameSession.ActionMove));
		}

		/// <summary>Its own dropped or bought units are new to the eye, but uncover nothing.</summary>
		[TestMethod]
		public void InFog_BuyingAUnit_CanBeTakenBack()
		{
			_board.AddBuilding(BuildingType.Factory, _red, 2, 2);
			var session = Session(foggy: true);

			AssertTakenBack(session, () => session.Execute(GameSession.ContextBuild, "Infantry", new Point(2, 2)));
		}
	}
}
