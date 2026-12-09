using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Boarding and dropping through the game session's menus (#41).</summary>
	[TestClass]
	public class GameSessionCargoTests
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
			_board.AddUnit("Infantry", _blue, 8, 8);
		}

		/// <summary>Puts a unit aboard a carrier on the board, as boarding through the session would.</summary>
		private Unit Aboard(string type, Unit carrier)
		{
			var unit = _board.AddUnit(type, carrier.Player, (int)carrier.Position.X, (int)carrier.Position.Y);
			_board.Units.Remove(unit);
			unit.Board(carrier);
			unit.Moved = false;
			return unit;
		}

		private GameSession Select(Unit unit)
		{
			var session = _board.Session();
			session.Select(unit);
			return session;
		}

		// ----- Menus

		[TestMethod]
		public void MenuForSelectedUnit_FriendlyCarrierForItsType_Board()
		{
			_board.AddUnit("Rig", _red, 1, 0);
			var session = Select(_board.AddUnit("Infantry", _red, 0, 0));

			var menu = session.MenuForSelectedUnit(new Vector2(1, 0));

			Assert.AreEqual(GameSession.ContextBoard, menu.Context);
			CollectionAssert.AreEqual(new[] { GameSession.ActionBoard, GameSession.ActionCancel }, menu.Actions.ToArray());
		}

		[TestMethod]
		public void MenuForSelectedUnit_FullCarrier_StillOffersBoard()
		{
			var rig = _board.AddUnit("Rig", _red, 1, 0);
			for (var i = 0; i < 4; ++i)
				Aboard("Infantry", rig);
			var session = Select(_board.AddUnit("Infantry", _red, 0, 0));

			Assert.AreEqual(GameSession.ContextBoard, session.MenuForSelectedUnit(new Vector2(1, 0)).Context);
		}

		[TestMethod]
		public void MenuForSelectedUnit_CarrierThatDoesntTakeItsType_IsNull()
		{
			_board.AddUnit("Rig", _red, 1, 0);
			var session = Select(_board.AddUnit("Tank", _red, 0, 0));

			Assert.IsNull(session.MenuForSelectedUnit(new Vector2(1, 0)));
		}

		[TestMethod]
		public void MenuForSelectedUnit_CarrierWithUnitsAboard_OffersDrop()
		{
			var rig = _board.AddUnit("Rig", _red, 0, 0);
			Aboard("Infantry", rig);
			var session = Select(rig);

			CollectionAssert.AreEqual(
				new[] { GameSession.ActionMove, GameSession.ActionMoveDefend, GameSession.ActionDrop, GameSession.ActionCancel },
				session.MenuForSelectedUnit(new Vector2(2, 0)).Actions.ToArray());
			CollectionAssert.AreEqual(
				new[] { GameSession.ActionDefend, GameSession.ActionDrop, GameSession.ActionCancel },
				session.MenuForSelectedUnit(Vector2.Zero).Actions.ToArray());
		}

		[TestMethod]
		public void MenuForSelectedUnit_ArmedCarrierWithAnEnemyInRange_OffersAttackWaitAndDrop()
		{
			var rig = _board.AddUnit("Rig", _red, 0, 0);
			Aboard("Infantry", rig);
			_board.AddUnit("Infantry", _blue, 1, 0);
			var session = Select(rig);

			CollectionAssert.AreEqual(
				new[] { GameSession.ActionAttack, GameSession.ActionDefend, GameSession.ActionDrop, GameSession.ActionCancel },
				session.MenuForSelectedUnit(Vector2.Zero).Actions.ToArray());
		}

		[TestMethod]
		public void MenuForSelectedUnit_EmptyCarrier_NoDrop()
		{
			var session = Select(_board.AddUnit("Rig", _red, 0, 0));

			CollectionAssert.DoesNotContain(session.MenuForSelectedUnit(new Vector2(2, 0)).Actions.ToArray(), GameSession.ActionDrop);
			CollectionAssert.DoesNotContain(session.MenuForSelectedUnit(Vector2.Zero).Actions.ToArray(), GameSession.ActionDrop);
		}

		// ----- Boarding

		[TestMethod]
		public void Execute_Board_TakesTheUnitOffTheMap()
		{
			var rig = _board.AddUnit("Rig", _red, 1, 0);
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			var session = Select(infantry);

			var message = session.Execute(GameSession.ContextBoard, GameSession.ActionBoard, new Vector2(1, 0));

			Assert.IsNull(message);
			CollectionAssert.DoesNotContain(session.Units, infantry);
			CollectionAssert.AreEqual(new[] { infantry }, rig.Cargo.ToArray());
			Assert.IsNull(session.SelectedUnit);
			Assert.AreSame(rig, session.UnitAt(new Vector2(1, 0)));
		}

		[TestMethod]
		public void Execute_Board_WithoutRoom_SaysSoAndChangesNothing()
		{
			var lander = _board.AddUnit("Lander", _red, 1, 0);
			Aboard("Tank", lander);
			Aboard("Infantry", lander);
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var session = Select(tank);

			var message = session.Execute(GameSession.ContextBoard, GameSession.ActionBoard, new Vector2(1, 0));

			Assert.AreEqual("Lander: not enough room left aboard for Tank.", message);
			Assert.AreEqual(2, lander.Cargo.Count);
			CollectionAssert.Contains(session.Units, tank);
			Assert.AreSame(tank, session.SelectedUnit);
			Assert.IsFalse(tank.Moved);
		}

		[TestMethod]
		public void Execute_Board_WhileCarryingUnits_SaysOnlyEmptyUnitsAndChangesNothing()
		{
			var lander = _board.AddUnit("Lander", _red, 1, 0);
			var recon = _board.AddUnit("Recon", _red, 0, 0);
			Aboard("Infantry", recon);
			var session = Select(recon);

			var message = session.Execute(GameSession.ContextBoard, GameSession.ActionBoard, new Vector2(1, 0));

			Assert.AreEqual("Only empty units can be carried by another unit.", message);
			Assert.AreEqual(0, lander.Cargo.Count);
			CollectionAssert.Contains(session.Units, recon);
			Assert.AreSame(recon, session.SelectedUnit);
		}

		[TestMethod]
		public void Execute_Board_OnATileWithoutACarrier_ChangesNothing()
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			var session = Select(infantry);

			Assert.IsNull(session.Execute(GameSession.ContextBoard, GameSession.ActionBoard, new Vector2(1, 0)));
			CollectionAssert.Contains(session.Units, infantry);
			Assert.IsFalse(infantry.Moved);
		}

		// ----- Dropping

		[TestMethod]
		public void Execute_Drop_MovesTheCarrierAndPutsTheUnitsAround()
		{
			var rig = _board.AddUnit("Rig", _red, 0, 0);
			var infantry = Aboard("Infantry", rig);
			var mech = Aboard("Mech", rig);
			var session = Select(rig);

			var message = session.Execute(GameSession.ContextMove, GameSession.ActionDrop, new Vector2(2, 2));

			Assert.IsNull(message);
			Assert.AreEqual(new Vector2(2, 2), rig.Position);
			Assert.IsTrue(rig.Moved);
			Assert.AreEqual(0, rig.Cargo.Count);
			Assert.AreEqual(new Vector2(1, 1), infantry.Position);
			Assert.AreEqual(new Vector2(2, 1), mech.Position);
			Assert.IsTrue(infantry.Moved && mech.Moved);
			CollectionAssert.IsSubsetOf(new[] { rig, infantry, mech }, session.Units);
			Assert.IsNull(session.SelectedUnit);
		}

		[TestMethod]
		public void Execute_Drop_WhenSomeDontFit_SaysHowManyStayAboard()
		{
			for (var y = 0; y < 9; ++y)
				for (var x = 0; x < 9; ++x)
					_board.Set(x, y, "Sea");
			_board.Set(3, 3, "Beach").Set(4, 3, "Plains");
			var lander = _board.AddUnit("Lander", _red, 3, 3);
			Aboard("Infantry", lander);
			Aboard("Mech", lander);
			Aboard("Tank", lander);
			var session = Select(lander);

			var message = session.Execute(GameSession.ContextWait, GameSession.ActionDrop, new Vector2(3, 3));

			Assert.AreEqual("Some units could not be dropped and stay aboard (2 left).", message);
			Assert.AreEqual(2, lander.Cargo.Count);
			Assert.IsTrue(lander.Moved);
		}

		[TestMethod]
		public void Execute_Drop_WhenNoneFit_SaysSoAndChangesNothing()
		{
			for (var y = 0; y < 9; ++y)
				for (var x = 0; x < 9; ++x)
					_board.Set(x, y, "Sea");
			_board.Set(3, 3, "Beach");
			var lander = _board.AddUnit("Lander", _red, 3, 3);
			Aboard("Tank", lander);
			var session = Select(lander);

			var message = session.Execute(GameSession.ContextWait, GameSession.ActionDrop, new Vector2(3, 3));

			Assert.AreEqual("There is no free tile nearby where the units aboard can be dropped.", message);
			Assert.AreEqual(1, lander.Cargo.Count);
			Assert.IsFalse(lander.Moved);
			Assert.AreSame(lander, session.SelectedUnit);
		}

		// ----- Losing units aboard

		[TestMethod]
		public void Execute_Attack_DestroyingACarrier_LosesTheUnitsAboard()
		{
			var rig = _board.AddUnit("Rig", _blue, 1, 0);
			Aboard("Infantry", rig);
			rig.Life = 1;
			var session = Select(_board.AddUnit("Tank", _red, 0, 0));

			session.Execute(GameSession.ContextDirectAttack, GameSession.ActionAttack, new Vector2(1, 0));

			CollectionAssert.DoesNotContain(session.Units, rig);
			Assert.AreEqual(1, _blue.Units.Count, "only the infantry at (8, 8) is left");
		}
	}
}
