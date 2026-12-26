using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// Moving uses gas (#151): as much as the move costs by the cheapest route, and a unit
	/// can't go further than its gas allows. The Tank here moves 6, the Infantry 3.
	/// </summary>
	[TestClass]
	public class GasTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(8, 3, _red, _blue);
		}

		private Unit Add(string type, Player player, int x, int y, int gas)
		{
			var unit = _board.AddUnit(type, player, x, y);
			unit.Restore(unit.Life, unit.Ammo, gas, false, false);
			return unit;
		}

		private GameSession Select(Unit unit)
		{
			var session = _board.Session();
			session.Select(unit);
			return session;
		}

		// ----- The budget

		[TestMethod]
		[DataRow(70, 6, DisplayName = "Plenty of gas: its movement")]
		[DataRow(6, 6, DisplayName = "Just enough")]
		[DataRow(4, 4, DisplayName = "Less gas than movement")]
		[DataRow(0, 0, DisplayName = "No gas")]
		public void MoveBudget_IsTheMovement_OrTheGasLeftWhenThatIsLess(int gas, int budget)
		{
			Assert.AreEqual(budget, Add("Tank", _red, 0, 1, gas).MoveBudget);
		}

		// ----- What a move costs

		[TestMethod]
		public void MoveTo_UsesTheMoveCost()
		{
			var tank = Add("Tank", _red, 0, 1, 70);

			tank.MoveTo(new Point(3, 1), _board.Battlefield);

			Assert.AreEqual(new Point(3, 1), tank.Position);
			Assert.AreEqual(67, tank.Gas);
			Assert.IsTrue(tank.Moved);
		}

		[TestMethod]
		public void MoveTo_OverMixedTerrain_UsesTheCheapestRoute()
		{
			// Straight through the woods costs 2 + 2 + 2 + 1 = 7; round them over the plains, 6.
			_board.Set(1, 1, "Wood").Set(2, 1, "Wood").Set(3, 1, "Wood");
			var tank = Add("Tank", _red, 0, 1, 70);

			tank.MoveTo(new Point(4, 1), _board.Battlefield);

			Assert.AreEqual(64, tank.Gas);
		}

		[TestMethod]
		public void MoveTo_ATileThatCostsMoreThanTheGasLeft_Throws()
		{
			var tank = Add("Tank", _red, 0, 1, 2);

			Assert.ThrowsExactly<InvalidOperationException>(() => tank.MoveTo(new Point(3, 1), _board.Battlefield));
			Assert.AreEqual(new Point(0, 1), tank.Position);
			Assert.AreEqual(2, tank.Gas);
		}

		[TestMethod]
		public void MoveTo_WithLessGasThanMovement_GoesAsFarAsTheGas()
		{
			var tank = Add("Tank", _red, 0, 1, 2);

			tank.MoveTo(new Point(2, 1), _board.Battlefield);

			Assert.AreEqual(new Point(2, 1), tank.Position);
			Assert.AreEqual(0, tank.Gas);
		}

		[TestMethod]
		public void MoveTo_ItsOwnTile_CostsNothing_EvenWithNoGas()
		{
			var tank = Add("Tank", _red, 0, 1, 0);

			tank.MoveTo(new Point(0, 1), _board.Battlefield);

			Assert.AreEqual(0, tank.Gas);
			Assert.IsTrue(tank.Moved);
		}

		[TestMethod]
		public void MoveTo_WhenAlreadyMoved_DoesNothing()
		{
			var tank = Add("Tank", _red, 0, 1, 70);
			tank.Moved = true;

			tank.MoveTo(new Point(7, 1), _board.Battlefield);

			Assert.AreEqual(new Point(0, 1), tank.Position);
			Assert.AreEqual(70, tank.Gas);
		}

		[TestMethod]
		[DataRow(-1)]
		[DataRow(71)]
		public void Move_WithGasOutsideWhatTheUnitHas_Throws(int gasUsed)
		{
			var tank = Add("Tank", _red, 0, 1, 70);

			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => tank.Move(new Point(1, 1), gasUsed));
			Assert.AreEqual(70, tank.Gas);
		}

		[TestMethod]
		public void GasTo_WithAReachFromAnotherTile_Throws()
		{
			var tank = Add("Tank", _red, 0, 1, 70);
			var reach = new MovementRange(_board.Battlefield, tank, tank.MoveBudget);
			tank.Move(new Point(1, 1), 1);

			Assert.ThrowsExactly<InvalidOperationException>(() => tank.GasTo(new Point(2, 1), reach));
		}

		// ----- The menu actions

		[TestMethod]
		[DataRow(GameSession.ActionMove)]
		[DataRow(GameSession.ActionMoveDefend)]
		public void MovingFromTheMenu_UsesGas(string action)
		{
			var tank = Add("Tank", _red, 0, 1, 70);
			var session = Select(tank);

			session.Execute(GameSession.ContextMove, action, new Point(5, 1));

			Assert.AreEqual(65, tank.Gas);
		}

		[TestMethod]
		public void AttackingAfterMoving_UsesTheGasToTheTileItAttacksFrom()
		{
			var infantry = Add("Infantry", _red, 0, 1, 99);
			var enemy = Add("Infantry", _blue, 3, 1, 99);
			var session = Select(infantry);

			session.Execute(GameSession.ContextDirectAttack, GameSession.ActionAttack, enemy.Position);

			Assert.AreEqual(new Point(2, 1), infantry.Position);
			Assert.AreEqual(97, infantry.Gas);
			Assert.IsTrue(enemy.Life < 100, "it attacked");
		}

		[TestMethod]
		public void AUnitWithNoGas_StillAttacksFromWhereItStands()
		{
			var infantry = Add("Infantry", _red, 0, 1, 0);
			var enemy = Add("Infantry", _blue, 1, 1, 99);
			var session = Select(infantry);

			session.Execute(GameSession.ContextDirectAttack, GameSession.ActionAttack, enemy.Position);

			Assert.AreEqual(new Point(0, 1), infantry.Position);
			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void Capturing_UsesGas()
		{
			_board.AddBuilding(BuildingType.City, null, 2, 1);
			var infantry = Add("Infantry", _red, 0, 1, 99);
			var session = Select(infantry);

			session.Execute(GameSession.ContextCapture, GameSession.ActionCapture, new Point(2, 1));

			Assert.AreEqual(97, infantry.Gas);
		}

		[TestMethod]
		public void Boarding_UsesTheGasToTheCarrier()
		{
			var infantry = Add("Infantry", _red, 0, 1, 99);
			var recon = Add("Recon", _red, 2, 1, 80);
			var session = Select(infantry);

			session.Execute(GameSession.ContextBoard, GameSession.ActionBoard, recon.Position);

			Assert.AreEqual(recon, infantry.Carrier);
			Assert.AreEqual(97, infantry.Gas);
		}

		[TestMethod]
		public void Dropping_UsesTheCarriersGas()
		{
			var recon = Add("Recon", _red, 0, 1, 80);
			Add("Infantry", _red, 0, 1, 99).Board(recon);
			_board.Units.Remove(recon.Cargo[0]);
			var session = Select(recon);

			session.Execute(GameSession.ContextMove, GameSession.ActionDrop, new Point(3, 1));

			Assert.AreEqual(new Point(3, 1), recon.Position);
			Assert.AreEqual(74, recon.Gas, "3 tiles of plains at 2 each");
		}

		[TestMethod]
		public void Merging_AddsTheGasLeftAfterTheMove()
		{
			var moving = Add("Infantry", _red, 0, 1, 99);
			var other = Add("Infantry", _red, 2, 1, 50);
			other.Life = 50;
			var session = Select(moving);

			session.Execute(GameSession.ContextMerge, GameSession.ActionMerge, other.Position);

			Assert.AreEqual(50 + 97, other.Gas);
		}
	}
}
