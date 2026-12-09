using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class PlayerAITests
	{
		private Player _human;
		private PlayerAI _ai;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_human = new Player(1, 1);
			_ai = new PlayerAI(2, 2);
			_board = new Board(9, 9, _human, _ai);
		}

		private void Think() => _ai.Think(_board.Terrains, _board.Buildings, _board.Units);

		[TestMethod]
		public void Think_CapturesABuildingInReach()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			var city = _board.AddBuilding("City", null, 2, 0);

			Think();

			Assert.AreEqual(new Vector2(2, 0), infantry.Position);
			Assert.AreEqual(10, city.CaptureStatus);
			Assert.AreSame(city, infantry.Capturing);
		}

		[TestMethod]
		public void Think_DoesntCaptureABuildingBehindAnEnemy()
		{
			var board = new Board(4, 1, _human, _ai);
			var infantry = board.AddUnit("Infantry", _ai, 0, 0);
			board.AddUnit("Infantry", _human, 1, 0);
			var city = board.AddBuilding("City", null, 2, 0);

			_ai.Think(board.Terrains, board.Buildings, board.Units);

			Assert.AreEqual(Vector2.Zero, infantry.Position, "it can't get past the enemy, so it attacks from where it is");
			Assert.IsNull(infantry.Capturing);
			Assert.AreEqual(20, city.CaptureStatus);
		}

		[TestMethod]
		public void Think_KeepsCapturing()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 2, 0);
			var city = _board.AddBuilding("City", _human, 2, 0);
			infantry.Capture(city);
			infantry.Moved = false;

			Think();

			Assert.AreSame(_ai, city.Player);
		}

		[TestMethod]
		public void Think_AttacksTheEnemyItCanHurtMost()
		{
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			var infantry = _board.AddUnit("Infantry", _human, 5, 4);
			var enemyTank = _board.AddUnit("Tank", _human, 3, 4);

			Think();

			Assert.AreEqual(25, infantry.Life, "machine gun: 75 damage");
			Assert.AreEqual(100, enemyTank.Life);
			Assert.AreEqual(new Vector2(4, 4), tank.Position, "already in range");
		}

		[TestMethod]
		public void Think_MovesNextToAnEnemyToAttack()
		{
			var tank = _board.AddUnit("Tank", _ai, 0, 0);
			var infantry = _board.AddUnit("Infantry", _human, 4, 0);

			Think();

			Assert.AreEqual(1f, System.Math.Abs(tank.Position.X - 4) + System.Math.Abs(tank.Position.Y - 0));
			Assert.IsTrue(infantry.Life < 100);
		}

		[TestMethod]
		public void Think_RemovesUnitsDestroyedInTheFight()
		{
			_board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Tank", _human, 1, 0);
			var victim = _board.AddUnit("Infantry", _human, 3, 3);
			victim.Life = 10;
			_board.AddUnit("Artillery", _ai, 3, 1); // 2 tiles from the victim

			Think();

			Assert.IsFalse(_board.Units.Contains(victim), "killed by the artillery");
		}

		[TestMethod]
		public void Think_AttackerKilledByTheCounterattack_IsRemoved()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Infantry", _human, 1, 0);
			infantry.Life = 30; // deals 16 damage, then takes 49 back

			Think();

			Assert.IsFalse(_board.Units.Contains(infantry));
		}

		[TestMethod]
		public void Think_DamagedUnitOnItsOwnBuilding_Waits()
		{
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			_board.AddBuilding("City", _ai, 4, 4);
			_board.AddUnit("Infantry", _human, 8, 8);
			tank.Life = 50;

			Think();

			Assert.AreEqual(new Vector2(4, 4), tank.Position);
			Assert.IsTrue(tank.Moved);
		}

		[TestMethod]
		public void Think_DamagedUnit_MovesToAnOwnBuildingToHeal()
		{
			var tank = _board.AddUnit("Tank", _ai, 0, 0);
			_board.AddBuilding("City", _ai, 3, 0);
			_board.AddUnit("Infantry", _human, 8, 8);
			tank.Life = 50;

			Think();

			Assert.AreEqual(new Vector2(3, 0), tank.Position);
		}

		[TestMethod]
		public void Think_AdvancesTowardsTheEnemyHeadquarters()
		{
			var tank = _board.AddUnit("Tank", _ai, 0, 0);
			_board.AddBuilding("Headquarter", _human, 8, 8);

			Think();

			var distance = System.Math.Abs(tank.Position.X - 8) + System.Math.Abs(tank.Position.Y - 8);
			Assert.AreEqual(10f, distance, "6 tiles closer than 16");
			Assert.IsTrue(tank.Moved);
		}

		[TestMethod]
		public void Think_OnTheEnemyHeadquarters_HeadsBackHome()
		{
			var tank = _board.AddUnit("Tank", _ai, 8, 8);
			_board.AddBuilding("Headquarter", _human, 8, 8);
			_board.AddBuilding("Headquarter", _ai, 0, 8);

			Think();

			Assert.IsTrue(tank.Position.X < 8, "moved towards its own headquarters");
		}

		[TestMethod]
		public void Think_NothingToDo_Waits()
		{
			var tank = _board.AddUnit("Tank", _ai, 0, 0);

			Think();

			Assert.AreEqual(Vector2.Zero, tank.Position);
			Assert.IsTrue(tank.Moved);
		}
	}
}
