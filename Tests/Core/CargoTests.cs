using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Carrying units: boarding, moving with the carrier, dropping and losing them (#41).</summary>
	[TestClass]
	public class CargoTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(8, 8, _red, _blue);
		}

		/// <summary>A unit of a player, off the map's unit list, already aboard a carrier.</summary>
		private Unit Aboard(string type, Unit carrier)
		{
			var unit = UnitCreator.Unit(type, carrier.Player, carrier.Position);
			unit.Board(carrier);
			return unit;
		}

		[TestMethod]
		public void CanBoard_ACarrierThatListsTheType_IsAllowed()
		{
			var rig = _board.AddUnit("Rig", _red, 1, 1);
			var infantry = _board.AddUnit("Infantry", _red, 1, 2);

			Assert.AreEqual(BoardCheck.Allowed, infantry.CanBoard(rig));
		}

		[TestMethod]
		public void CanBoard_ATypeTheCarrierDoesntList_IsNotCarried()
		{
			var rig = _board.AddUnit("Rig", _red, 1, 1);
			var bike = _board.AddUnit("Bike", _red, 1, 2);

			Assert.AreEqual(BoardCheck.NotCarried, bike.CanBoard(rig));
		}

		[TestMethod]
		public void CanBoard_AnEnemyCarrier_IsNotCarried()
		{
			var rig = _board.AddUnit("Rig", _blue, 1, 1);
			var infantry = _board.AddUnit("Infantry", _red, 1, 2);

			Assert.AreEqual(BoardCheck.NotCarried, infantry.CanBoard(rig));
		}

		[TestMethod]
		public void CanBoard_ItsOwnTile_IsNotCarried()
		{
			var lander = _board.AddUnit("Lander", _red, 1, 1);

			Assert.AreEqual(BoardCheck.NotCarried, lander.CanBoard(lander));
		}

		[TestMethod]
		public void CanBoard_AUnitCarryingUnits_IsNotEmpty()
		{
			var lander = _board.AddUnit("Lander", _red, 1, 1);
			var recon = _board.AddUnit("Recon", _red, 1, 2);
			Aboard("Infantry", recon);

			Assert.AreEqual(BoardCheck.NotEmpty, recon.CanBoard(lander));
		}

		[TestMethod]
		public void CanBoard_AnEmptyUnitThatCouldCarry_IsAllowed()
		{
			var lander = _board.AddUnit("Lander", _red, 1, 1);
			var recon = _board.AddUnit("Recon", _red, 1, 2);

			Assert.AreEqual(BoardCheck.Allowed, recon.CanBoard(lander));
		}

		[TestMethod]
		public void CanBoard_CountsTheSizesAboard()
		{
			// Lander: capacity 4. Tank: size 2. Infantry: size 1. Medium Tank: size 3.
			var lander = _board.AddUnit("Lander", _red, 1, 1);
			Aboard("Tank", lander);
			Aboard("Infantry", lander);

			Assert.AreEqual(1, lander.FreeRoom);
			Assert.AreEqual(BoardCheck.Allowed, _board.AddUnit("Mech", _red, 1, 2).CanBoard(lander));
			Assert.AreEqual(BoardCheck.NoRoom, _board.AddUnit("Tank", _red, 2, 1).CanBoard(lander));
			Assert.AreEqual(BoardCheck.NoRoom, _board.AddUnit("Medium Tank", _red, 0, 1).CanBoard(lander));
		}

		[TestMethod]
		[DataRow("Infantry,Infantry,Infantry,Infantry")]
		[DataRow("War Tank")]
		[DataRow("Tank,Anti-Tank")]
		[DataRow("Tank,Infantry,Mech")]
		public void Board_FillsTheCapacityExactly(string cargo)
		{
			var lander = _board.AddUnit("Lander", _red, 1, 1);
			foreach (var type in cargo.Split(','))
				Aboard(type, lander);

			Assert.AreEqual(0, lander.FreeRoom);
			Assert.AreEqual(BoardCheck.NoRoom, _board.AddUnit("Infantry", _red, 1, 2).CanBoard(lander));
		}

		[TestMethod]
		public void Board_PutsTheUnitAboardAndEndsItsTurn()
		{
			var rig = _board.AddUnit("Rig", _red, 1, 1);
			var infantry = _board.AddUnit("Infantry", _red, 1, 2);

			infantry.Board(rig);

			CollectionAssert.AreEqual(new[] { infantry }, rig.Cargo.ToArray());
			Assert.AreSame(rig, infantry.Carrier);
			Assert.AreEqual(rig.Position, infantry.Position);
			Assert.IsTrue(infantry.Moved);
			CollectionAssert.Contains(_red.Units, infantry);
		}

		[TestMethod]
		public void Board_StopsACapture()
		{
			var city = _board.AddBuilding("City", null, 1, 2);
			var rig = _board.AddUnit("Rig", _red, 1, 1);
			var infantry = _board.AddUnit("Infantry", _red, 1, 2);
			infantry.Capture(city);
			infantry.Moved = false;

			infantry.Board(rig);

			Assert.IsNull(infantry.Capturing);
			Assert.AreEqual(20, city.CaptureStatus);
		}

		[TestMethod]
		public void Board_WhenNotAllowed_Throws()
		{
			var rig = _board.AddUnit("Rig", _red, 1, 1);
			var tank = _board.AddUnit("Tank", _red, 1, 2);

			Assert.ThrowsExactly<InvalidOperationException>(() => tank.Board(rig));
			Assert.AreEqual(0, rig.Cargo.Count);
		}

		[TestMethod]
		public void Move_TakesTheUnitsAboardAlong()
		{
			var rig = _board.AddUnit("Rig", _red, 1, 1);
			var infantry = Aboard("Infantry", rig);

			rig.Move(new Vector2(4, 3));

			Assert.AreEqual(new Vector2(4, 3), infantry.Position);
		}

		[TestMethod]
		public void Die_LosesTheUnitsAboard()
		{
			var lander = _board.AddUnit("Lander", _red, 1, 1);
			var recon = Aboard("Recon", lander);
			var tank = Aboard("Tank", lander);

			lander.Die();

			Assert.AreEqual(0, _red.Units.Count);
			Assert.AreEqual(0, lander.Cargo.Count);
			CollectionAssert.DoesNotContain(_red.Units, recon);
			CollectionAssert.DoesNotContain(_red.Units, tank);
		}

		[TestMethod]
		public void Die_InBattle_LosesTheUnitsAboard()
		{
			var rig = _board.AddUnit("Rig", _red, 1, 1);
			Aboard("Infantry", rig);
			var tank = _board.AddUnit("War Tank", _blue, 2, 1);
			rig.Life = 1;

			tank.Attack(rig, _board.Terrains);

			Assert.AreEqual(0, _red.Units.Count);
		}

		[TestMethod]
		public void PlanDrop_UsesTheNearestTilesFirst_TopToBottomLeftToRight()
		{
			var lander = _board.AddUnit("Rig", _red, 3, 3);
			var first = Aboard("Infantry", lander);
			var second = Aboard("Mech", lander);

			var plan = lander.PlanDrop(lander.Position, _board.Terrains, _board.Units);

			Assert.AreEqual(2, plan.Count);
			Assert.AreSame(first, plan[0].Unit);
			Assert.AreEqual(new Vector2(2, 2), plan[0].Tile);
			Assert.AreSame(second, plan[1].Unit);
			Assert.AreEqual(new Vector2(3, 2), plan[1].Tile);
		}

		[TestMethod]
		public void PlanDrop_SkipsTakenTilesAndUsesTheSecondRing()
		{
			var rig = _board.AddUnit("Rig", _red, 3, 3);
			for (var y = 2; y <= 4; ++y)
				for (var x = 2; x <= 4; ++x)
					if (x != 3 || y != 3)
						_board.AddUnit("Infantry", _blue, x, y);
			Aboard("Infantry", rig);

			var plan = rig.PlanDrop(rig.Position, _board.Terrains, _board.Units);

			Assert.AreEqual(new Vector2(1, 1), plan.Single().Tile);
		}

		[TestMethod]
		public void PlanDrop_NeverFurtherThanTwoTiles()
		{
			var rig = _board.AddUnit("Rig", _red, 3, 3);
			Aboard("Infantry", rig);
			for (var y = 0; y < 8; ++y)
				for (var x = 0; x < 8; ++x)
					if (Math.Max(Math.Abs(x - 3), Math.Abs(y - 3)) is 1 or 2)
						_board.Set(x, y, "Sea");

			Assert.AreEqual(0, rig.PlanDrop(rig.Position, _board.Terrains, _board.Units).Count);
		}

		[TestMethod]
		public void PlanDrop_OnlyOnTerrainTheUnitCanStandOn()
		{
			// A lander on a beach, sea all around except one plain.
			for (var y = 0; y < 8; ++y)
				for (var x = 0; x < 8; ++x)
					_board.Set(x, y, "Sea");
			_board.Set(3, 3, "Beach").Set(5, 4, "Plains");
			var lander = _board.AddUnit("Lander", _red, 3, 3);
			var tank = Aboard("Tank", lander);

			var plan = lander.PlanDrop(lander.Position, _board.Terrains, _board.Units);

			Assert.AreSame(tank, plan.Single().Unit);
			Assert.AreEqual(new Vector2(5, 4), plan.Single().Tile);
		}

		[TestMethod]
		public void PlanDrop_WhenNotAllFit_LeavesTheRestOut()
		{
			for (var y = 0; y < 8; ++y)
				for (var x = 0; x < 8; ++x)
					_board.Set(x, y, "Sea");
			_board.Set(3, 3, "Beach").Set(4, 3, "Plains");
			var lander = _board.AddUnit("Lander", _red, 3, 3);
			var first = Aboard("Infantry", lander);
			Aboard("Mech", lander);

			var plan = lander.PlanDrop(lander.Position, _board.Terrains, _board.Units);

			Assert.AreSame(first, plan.Single().Unit);
		}

		[TestMethod]
		public void PlanDrop_FromAnotherTile_FreesTheCarriersOwnTile()
		{
			var rig = _board.AddUnit("Rig", _red, 0, 0);
			Aboard("Infantry", rig);
			for (var y = 0; y < 8; ++y)
				for (var x = 0; x < 8; ++x)
					if ((x, y) != (0, 0) && (x, y) != (1, 1))
						_board.Set(x, y, "Sea");
			_board.Set(1, 1, "Plains");

			var plan = rig.PlanDrop(new Vector2(1, 1), _board.Terrains, _board.Units);

			Assert.AreEqual(Vector2.Zero, plan.Single().Tile);
		}

		[TestMethod]
		public void PlanDrop_AtTheMapEdge_StaysOnTheMap()
		{
			var rig = _board.AddUnit("Rig", _red, 0, 0);
			Aboard("Infantry", rig);

			Assert.AreEqual(new Vector2(1, 0), rig.PlanDrop(rig.Position, _board.Terrains, _board.Units).Single().Tile);
		}

		[TestMethod]
		public void PlanDrop_ChangesNothing()
		{
			var rig = _board.AddUnit("Rig", _red, 3, 3);
			var infantry = Aboard("Infantry", rig);

			rig.PlanDrop(rig.Position, _board.Terrains, _board.Units);

			Assert.AreSame(rig, infantry.Carrier);
			Assert.AreEqual(rig.Position, infantry.Position);
		}

		[TestMethod]
		public void DropAt_PutsTheUnitOnTheTileDoneForTheTurn()
		{
			var rig = _board.AddUnit("Rig", _red, 3, 3);
			var infantry = Aboard("Infantry", rig);
			infantry.Moved = false;

			infantry.DropAt(new Vector2(2, 2));

			Assert.AreEqual(new Vector2(2, 2), infantry.Position);
			Assert.IsNull(infantry.Carrier);
			Assert.IsTrue(infantry.Moved);
			Assert.AreEqual(0, rig.Cargo.Count);
		}

		[TestMethod]
		public void DropAt_WhenNotAboard_Throws()
		{
			var infantry = _board.AddUnit("Infantry", _red, 3, 3);

			Assert.ThrowsExactly<InvalidOperationException>(() => infantry.DropAt(Vector2.Zero));
		}
	}
}
