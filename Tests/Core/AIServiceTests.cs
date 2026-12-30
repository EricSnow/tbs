using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// AI units out of ammo, or with 30% life or less, go back to a building that repairs
	/// and resupplies them (#201), however far, instead of holding the front (#177). The Tank
	/// here moves 6 on plains and has 6 shots for its gun, and a machine gun.
	/// </summary>
	[TestClass]
	public class AIServiceTests
	{
		private Player _human;
		private PlayerAI _ai;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_human = new Player(1, 1);
			_ai = new PlayerAI(2, 2);
			_board = new Board(20, 3, _human, _ai);
		}

		private Unit Tank(int x, int life = 100, int ammo = 6)
		{
			var tank = _board.AddUnit("Tank", _ai, x, 1);
			tank.Restore(life, ammo, tank.Gas, false, false);
			return tank;
		}

		/// <summary>An enemy next to the unit's tile, which it would attack.</summary>
		private Unit EnemyNextTo(Unit unit) =>
			_board.AddUnit("Infantry", _human, unit.Position.X + 1, unit.Position.Y);

		private void Think() => _ai.Think(_board.Battlefield, _board.Catalog);

		[TestMethod]
		public void AUnitOutOfAmmo_HeadsForAFactoryBeyondThisTurnsReach_InsteadOfAttacking()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 1);
			var tank = Tank(17, ammo: 0);
			var enemy = EnemyNextTo(tank);

			Think();

			Assert.AreEqual(new Point(11, 1), tank.Position);
			Assert.AreEqual(64, tank.Gas);
			Assert.AreEqual(100, enemy.Life, "its machine gun could have fired");
		}

		[TestMethod]
		public void AUnitAt30PercentLife_HeadsForAFactoryBeyondThisTurnsReach_InsteadOfAttacking()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 1);
			var tank = Tank(17, life: 30);
			var enemy = EnemyNextTo(tank);

			Think();

			Assert.AreEqual(new Point(11, 1), tank.Position);
			Assert.AreEqual(100, enemy.Life);
		}

		[TestMethod]
		public void AUnitAt31PercentLifeWithAmmo_Attacks()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 1);
			var tank = Tank(17, life: 31);
			var enemy = EnemyNextTo(tank);

			Think();

			Assert.IsTrue(enemy.Life < 100);
			Assert.AreNotEqual(new Point(11, 1), tank.Position);
		}

		[TestMethod]
		public void AServicingBuildingInReach_IsMovedOnto()
		{
			// Any of the player's buildings services a unit from a factory.
			var city = _board.AddBuilding(BuildingType.City, _ai, 2, 1);
			var tank = Tank(6, life: 20);
			EnemyNextTo(tank);

			Think();

			Assert.AreEqual(city.Position, tank.Position);
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		public void TheNearestServicingBuilding_IsChosen()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 0, 1);
			var city = _board.AddBuilding(BuildingType.City, _ai, 19, 0);
			var tank = Tank(12, ammo: 0);

			Think();

			Assert.IsTrue(tank.Position.X > 12, "the city is 8 tiles away, the factory 12");
		}

		[TestMethod]
		public void AUnitOnAServicingBuilding_WaitsThere()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 1);
			var tank = Tank(1, ammo: 0);
			var enemy = EnemyNextTo(tank);

			Think();

			Assert.AreEqual(new Point(1, 1), tank.Position);
			Assert.IsTrue(tank.Defending);
			Assert.AreEqual(100, enemy.Life);
		}

		[TestMethod]
		public void AUnitWhoseRepairIsPaidFor_FightsAgainOnceAboveTheLife()
		{
			_board.AddBuilding(BuildingType.City, _ai, 0, 0);
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 1);
			var tank = Tank(1, life: 20);
			var enemy = EnemyNextTo(tank);
			var session = _board.Session();

			session.EndTurn();
			session.PlayAIStep();

			Assert.AreEqual(600, _ai.Money, "2000 income, less 1400 for 20 life of a 7000 Tank (#208)");
			Assert.IsTrue(enemy.Life < 100, "with 40 life, it attacks");
		}

		[TestMethod]
		public void AUnitWhoseRepairIsTooExpensive_WaitsForTheMoney()
		{
			_board.AddBuilding(BuildingType.City, _ai, 1, 1);
			var warTank = _board.AddUnit("War Tank", _ai, 1, 1);
			warTank.Life = 20;
			var enemy = EnemyNextTo(warTank);
			var session = _board.Session();

			session.EndTurn();
			session.PlayAIStep();

			Assert.AreEqual(20, warTank.Life, "10 life of a 16000 War Tank costs 1600 (#208), more than the 1000 income");
			Assert.AreEqual(new Point(1, 1), warTank.Position);
			Assert.IsTrue(warTank.Defending);
			Assert.AreEqual(100, enemy.Life);

			session.PlayAIStep(); // nothing left to play or buy: the AI's turn ends
			session.EndTurn();

			Assert.AreEqual(30, warTank.Life, "the second day's income pays for 10 life");
		}

		[TestMethod]
		public void WithNoBuildingOfItsOwn_AUnitOutOfAmmo_FightsOn()
		{
			_board.AddBuilding(BuildingType.Factory, _human, 1, 1);
			var tank = Tank(17, ammo: 0);
			var enemy = EnemyNextTo(tank);

			Think();

			Assert.IsTrue(enemy.Life < 100, "with its machine gun");
		}

		[TestMethod]
		public void ABuildingAnotherUnitStandsOn_DoesntCount()
		{
			var factory = _board.AddBuilding(BuildingType.Factory, _ai, 1, 1);
			var tank = Tank(17, ammo: 0);
			var enemy = EnemyNextTo(tank);
			_board.AddUnit("Infantry", _ai, factory.Position.X, factory.Position.Y);

			Think();

			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void AUnitWithoutAMainWeapon_IsNeverOutOfAmmo()
		{
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 1);
			var flare = _board.AddUnit("Flare", _ai, 17, 1);
			var enemy = EnemyNextTo(flare);

			Think();

			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void TheAI_AsksTheServiceDecision()
		{
			var decision = A.Fake<IDecision<ServiceRequest, ServiceResponse>>();
			A.CallTo(() => decision.Decide(A<ServiceRequest>._)).Returns(ServiceResponse.Back("test"));
			var factory = DecisionFactory.CreateDefault();
			factory.Register(ServiceDecision.DecisionName, () => decision);
			_ai = new PlayerAI(2, 2, 0, factory);
			_board = new Board(20, 3, _human, _ai);
			_board.AddBuilding(BuildingType.Factory, _ai, 1, 1);
			var tank = Tank(17, life: 90, ammo: 5);
			var enemy = EnemyNextTo(tank);

			Think();

			A.CallTo(() => decision.Decide(new ServiceRequest(90, false))).MustHaveHappenedOnceExactly();
			Assert.AreEqual(new Point(11, 1), tank.Position);
			Assert.AreEqual(100, enemy.Life);
		}
	}
}
