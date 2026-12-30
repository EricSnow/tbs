using System.Linq;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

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

		private void Think() => _ai.Think(_board.Battlefield, _board.Catalog);

		[TestMethod]
		public void Think_CapturesABuildingInReach()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			var city = _board.AddBuilding(BuildingType.City, null, 2, 0);

			Think();

			Assert.AreEqual(new Point(2, 0), infantry.Position);
			Assert.AreSame(_ai, city.Player, "a neutral building is taken at once (#77)");
		}

		[TestMethod]
		public void Think_WithSeveralBuildingsInReach_CapturesTheLastRowByRow()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 4, 4);
			var nearest = _board.AddBuilding(BuildingType.City, null, 4, 3);
			_board.AddBuilding(BuildingType.City, null, 2, 5);
			var last = _board.AddBuilding(BuildingType.City, null, 5, 5);

			Think();

			Assert.AreEqual(last.Position, infantry.Position);
			Assert.AreSame(_ai, last.Player);
			Assert.IsNull(nearest.Player);
		}

		[TestMethod]
		public void Think_DoesntCaptureABuildingBehindAnEnemy()
		{
			var board = new Board(4, 1, _human, _ai);
			var infantry = board.AddUnit("Infantry", _ai, 0, 0);
			board.AddUnit("Infantry", _human, 1, 0);
			var city = board.AddBuilding(BuildingType.City, null, 2, 0);

			_ai.Think(board.Battlefield, board.Catalog);

			Assert.AreEqual(Point.Zero, infantry.Position, "it can't get past the enemy, so it attacks from where it is");
			Assert.IsNull(city.Player);
		}

		[TestMethod]
		public void Think_NeutralizesAnEnemyBuilding_ThenTakesIt()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 2, 0);
			var city = _board.AddBuilding(BuildingType.City, _human, 2, 0);

			Think();
			Assert.IsNull(city.Player, "first the enemy's building turns neutral");

			_ai.NextTurn();
			Think();
			Assert.AreSame(_ai, city.Player);
			Assert.AreEqual(new Point(2, 0), infantry.Position);
		}

		[TestMethod]
		public void Think_AttacksTheEnemyWhoseLossCostsItsPlayerMost()
		{
			// Before #176 the AI hit the infantry, which it hurts most (67%). But 49% of a
			// Tank is worth more than 67% of an Infantry, even after the Tank fires back.
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			var infantry = _board.AddUnit("Infantry", _human, 5, 4);
			var enemyTank = _board.AddUnit("Tank", _human, 3, 4);

			Think();

			Assert.AreEqual(100, infantry.Life);
			Assert.AreEqual(51, enemyTank.Life, "55 base damage, less the plains' defence star (#85)");
			Assert.AreEqual(new Point(4, 4), tank.Position, "already in range, and the tiles beside the enemy are no better");
		}

		[TestMethod]
		public void Think_AttacksFromTheBestDefendedTile()
		{
			// Of the tiles beside the enemy, the wood comes last row by row, but the enemy
			// firing back does least damage there (#176).
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			var enemy = _board.AddUnit("Tank", _human, 6, 4);
			_board.Set(6, 5, "Wood");

			Think();

			Assert.AreEqual(new Point(6, 5), tank.Position);
			Assert.AreEqual(51, enemy.Life);
		}

		[TestMethod]
		public void Think_DoesntAttackWhenTheCounterAttackCostsMore()
		{
			// 18% of a War Tank (288,000) for about 68% of a Tank (476,000). Before #176 the
			// AI attacked anything it could do 10% to.
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			var warTank = _board.AddUnit("War Tank", _human, 5, 4);

			Think();

			Assert.AreEqual(100, warTank.Life);
			Assert.AreEqual(100, tank.Life);
		}

		[TestMethod]
		public void Think_AttacksAnEnemyOnItsHeadquarters_WhateverItCosts()
		{
			_board.AddBuilding(BuildingType.Headquarter, _ai, 5, 4);
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			var warTank = _board.AddUnit("War Tank", _human, 5, 4);

			Think();

			Assert.IsTrue(warTank.Life < 100, "the War Tank could capture the headquarters");
			Assert.IsTrue(tank.Life < 100);
		}

		[TestMethod]
		public void Think_AsksTheAttackDecision_AndMakesTheAttackItChooses()
		{
			var decision = A.Fake<IDecision<AttackRequest, AttackResponse>>();
			A.CallTo(() => decision.Decide(A<AttackRequest>._)).Returns(AttackResponse.Attack(1, 1, "test"));
			var factory = DecisionFactory.CreateDefault();
			factory.Register(AttackDecision.DecisionName, () => decision);
			var ai = new PlayerAI(2, 2, 0, factory);
			var board = new Board(9, 9, _human, ai);
			var tank = board.AddUnit("Tank", ai, 4, 4);
			var infantry = board.AddUnit("Infantry", _human, 5, 4);
			var expected = tank.Forecast(infantry, tank.Position, board.Battlefield);

			ai.Think(board.Battlefield, board.Catalog);

			A.CallTo(() => decision.Decide(A<AttackRequest>.That.Matches(r =>
				r.Options.Count == 4
				&& r.Options[0] == new AttackOption(expected.Dealt, expected.Taken, 100, 1500, 7000)
				&& r.Options.All(o => !o.AttackerDestroyed && !o.TargetOnOwnHeadquarters))))
				.MustHaveHappenedOnceExactly();
			Assert.AreEqual(new Point(5, 3), tank.Position, "option 1: the first tile beside the enemy, after where the tank stands");
			Assert.IsTrue(infantry.Life < 100);
		}

		[TestMethod]
		public void Think_WhenTheAttackDecisionChoosesNothing_DoesntAttack()
		{
			var decision = A.Fake<IDecision<AttackRequest, AttackResponse>>();
			A.CallTo(() => decision.Decide(A<AttackRequest>._)).Returns(AttackResponse.Nothing("test"));
			var factory = DecisionFactory.CreateDefault();
			factory.Register(AttackDecision.DecisionName, () => decision);
			var ai = new PlayerAI(2, 2, 0, factory);
			var board = new Board(9, 9, _human, ai);
			board.AddUnit("Tank", ai, 4, 4);
			var infantry = board.AddUnit("Infantry", _human, 5, 4);

			ai.Think(board.Battlefield, board.Catalog);

			Assert.AreEqual(100, infantry.Life);
		}

		[TestMethod]
		public void PlayNextUnit_WithAFriendOnTheFirstTileToAttackFrom_AttacksFromAnother()
		{
			var tank = _board.AddUnit("Tank", _ai, 3, 3);
			var friend = _board.AddUnit("Tank", _ai, 5, 2);
			var enemy = _board.AddUnit("Infantry", _human, 5, 3);

			_ai.PlayNextUnit(_board.Battlefield, _board.Catalog);

			Assert.AreEqual(new Point(5, 2), friend.Position);
			Assert.AreEqual(new Point(4, 3), tank.Position, "the next free tile beside the enemy (#110)");
			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void Think_PrefersAnEnemyInTheOpen_ToTheSameEnemyInAWood()
		{
			// Listed first, the infantry in the wood would win a tie (#85).
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			var inWood = _board.AddUnit("Infantry", _human, 5, 4);
			var onRoad = _board.AddUnit("Infantry", _human, 3, 4);
			_board.Set(5, 4, "Wood").Set(3, 4, "Road");

			Think();

			Assert.AreEqual(100, inWood.Life);
			Assert.AreEqual(25, onRoad.Life, "75 damage with no defence star");
			Assert.AreEqual(new Point(4, 4), tank.Position);
		}

		[TestMethod]
		public void Think_BetweenTwoEqualTargets_AttacksTheFirstOne()
		{
			_board.AddUnit("Tank", _ai, 4, 4);
			var first = _board.AddUnit("Infantry", _human, 5, 4);
			var second = _board.AddUnit("Infantry", _human, 3, 4);

			Think();

			Assert.IsTrue(first.Life < Unit.MaxLife);
			Assert.AreEqual(Unit.MaxLife, second.Life);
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
			// 2 tiles from the victim, and too far from the tank: 63% of a Tank is worth more
			// than finishing off 10% of an Infantry (#176).
			_board.AddUnit("Artillery", _ai, 5, 3);

			Think();

			Assert.IsFalse(_board.Units.Contains(victim), "killed by the artillery");
		}

		[TestMethod]
		public void Think_AttackerKilledByTheCounterattack_IsRemoved()
		{
			// A trade this bad is only worth it to keep the enemy off the headquarters (#176).
			_board.AddBuilding(BuildingType.Headquarter, _ai, 1, 0);
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddUnit("Infantry", _human, 1, 0);
			infantry.Life = 30; // deals 9 damage, then takes 53 back

			Think();

			Assert.IsFalse(_board.Units.Contains(infantry));
		}

		[TestMethod]
		public void Think_DamagedUnitOnItsOwnBuilding_Waits()
		{
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			_board.AddBuilding(BuildingType.City, _ai, 4, 4);
			_board.AddUnit("Infantry", _human, 8, 8);
			tank.Life = 50;

			Think();

			Assert.AreEqual(new Point(4, 4), tank.Position);
			Assert.IsTrue(tank.Moved);
		}

		[TestMethod]
		public void Think_DamagedUnit_MovesToAnOwnBuildingToHeal()
		{
			var tank = _board.AddUnit("Tank", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, _ai, 3, 0);
			_board.AddUnit("Infantry", _human, 8, 8);
			tank.Life = 50;

			Think();

			Assert.AreEqual(new Point(3, 0), tank.Position);
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		public void Think_WithSeveralBuildingsToHealOn_MovesToTheLastRowByRow()
		{
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			_board.AddBuilding(BuildingType.City, _ai, 4, 3);
			_board.AddBuilding(BuildingType.City, _ai, 2, 6);
			_board.AddBuilding(BuildingType.City, _ai, 6, 6);
			tank.Life = 50;

			Think();

			Assert.AreEqual(new Point(6, 6), tank.Position);
		}

		[TestMethod]
		[DataRow(90, true)]
		[DataRow(91, false)]
		public void Think_StaysToHeal_OnlyAt90LifeOrLess(int life, bool stays)
		{
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			_board.AddBuilding(BuildingType.City, _ai, 4, 4);
			_board.AddBuilding(BuildingType.Headquarter, _human, 8, 8);
			tank.Life = life;

			Think();

			Assert.AreEqual(stays, tank.Position == new Point(4, 4));
		}

		// ----- Healing only where the game heals the unit (#111)

		[TestMethod]
		public void Think_DamagedAircraftOnItsOwnCity_AdvancesInsteadOfWaitingThere()
		{
			var fighter = _board.AddUnit("Fighter", _ai, 4, 4);
			_board.AddBuilding(BuildingType.City, _ai, 4, 4);
			_board.AddBuilding(BuildingType.Headquarter, _human, 8, 8);
			fighter.Life = 50;

			Think();

			Assert.AreEqual(1, DistanceToCorner(fighter.Position), "next to the enemy headquarters: a City never heals it");
			Assert.IsTrue(fighter.Moved);
		}

		[TestMethod]
		public void Think_DamagedAircraft_GoesToTheAirportRatherThanTheCity()
		{
			var fighter = _board.AddUnit("Fighter", _ai, 0, 0);
			_board.AddBuilding(BuildingType.Airport, _ai, 3, 0);
			_board.AddBuilding(BuildingType.City, _ai, 0, 3);
			fighter.Life = 50;

			Think();

			Assert.AreEqual(new Point(3, 0), fighter.Position);
		}

		[TestMethod]
		public void Think_DamagedAircraftOnItsOwnAirport_Waits()
		{
			var fighter = _board.AddUnit("Fighter", _ai, 4, 4);
			_board.AddBuilding(BuildingType.Airport, _ai, 4, 4);
			_board.AddBuilding(BuildingType.Headquarter, _human, 8, 8);
			fighter.Life = 50;

			Think();

			Assert.AreEqual(new Point(4, 4), fighter.Position);
		}

		[TestMethod]
		public void Think_DamagedAircraftWithOnlyACityInReach_KeepsAdvancing()
		{
			var fighter = _board.AddUnit("Fighter", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, _ai, 3, 0);
			_board.AddBuilding(BuildingType.Headquarter, _human, 8, 8);
			fighter.Life = 50;

			Think();

			Assert.AreEqual(7, DistanceToCorner(fighter.Position), "9 tiles closer than 16, like an undamaged one");
		}

		/// <summary>Tiles between a position and (8, 8), where these tests put the enemy headquarters.</summary>
		private static int DistanceToCorner(Point position) => 8 - position.X + 8 - position.Y;

		[TestMethod]
		public void Think_AdvancesTowardsTheEnemyHeadquarters()
		{
			var tank = _board.AddUnit("Tank", _ai, 0, 0);
			_board.AddBuilding(BuildingType.Headquarter, _human, 8, 8);

			Think();

			var distance = System.Math.Abs(tank.Position.X - 8) + System.Math.Abs(tank.Position.Y - 8);
			Assert.AreEqual(10f, distance, "6 tiles closer than 16");
			Assert.IsTrue(tank.Moved);
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		[DataRow(4, 0, 4, 8, true)]
		[DataRow(0, 4, 8, 4, false)]
		public void Think_WithTwoEnemyHeadquarters_AdvancesOnTheLowestThenTheLeftmost(int x1, int y1, int x2, int y2, bool second)
		{
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			_board.AddBuilding(BuildingType.Headquarter, _human, x1, y1);
			_board.AddBuilding(BuildingType.Headquarter, new Player(3, 3), x2, y2);

			Think();

			var target = second ? new Point(x2, y2) : new Point(x1, y1);
			Assert.AreEqual(1, System.Math.Abs(tank.Position.X - target.X) + System.Math.Abs(tank.Position.Y - target.Y));
		}

		// ----- Neutral headquarters (#133)

		[TestMethod]
		public void Think_AdvancesOnAPlayerStillInTheGame_NotOnTheHeadquartersOfOneWhoIsOut()
		{
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			_board.AddBuilding(BuildingType.Headquarter, _human, 4, 0);
			var beaten = new Player(3, 3);
			_board.AddBuilding(BuildingType.Headquarter, beaten, 4, 8).Player = null;
			beaten.Defeat("out");

			Think();

			Assert.AreEqual(new Point(4, 1), tank.Position);
		}

		[TestMethod]
		public void Think_WithOnlyAHeadquartersNobodyStartedWith_StaysAndDefends()
		{
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			_board.AddBuilding(BuildingType.Headquarter, null, 4, 8);

			Think();

			Assert.AreEqual(new Point(4, 4), tank.Position);
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		public void Think_AHeadquartersMadeNeutral_WhoseOwnerIsStillInTheGame_IsStillAdvancedOn()
		{
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			_board.AddBuilding(BuildingType.Headquarter, _human, 4, 8).Player = null;

			Think();

			Assert.AreEqual(new Point(4, 7), tank.Position, "taking it still beats its player");
		}

		/// <summary>
		/// A one-tile corridor along the top row, the rest sea, with the enemy
		/// headquarters at its far end and an enemy Fighter on it, which a Tank can't hit.
		/// </summary>
		private Unit CorridorWithAFighterAt(int fighterX)
		{
			for (var y = 1; y < 9; y++)
				for (var x = 0; x < 9; x++)
					_board.Set(x, y, "Sea");
			_board.AddBuilding(BuildingType.Headquarter, _human, 8, 0);
			return _board.AddUnit("Fighter", _human, fighterX, 0);
		}

		[TestMethod]
		public void Think_AnEnemyInTheWay_StopsBeforeIt()
		{
			CorridorWithAFighterAt(3);
			var tank = _board.AddUnit("Tank", _ai, 0, 0);

			Think();

			Assert.AreEqual(new Point(2, 0), tank.Position, "it can't walk through the Fighter (#136)");
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		public void Think_AlreadyNextToAnEnemyInTheWay_StaysPut()
		{
			CorridorWithAFighterAt(3);
			var tank = _board.AddUnit("Tank", _ai, 2, 0);

			Think();

			Assert.AreEqual(new Point(2, 0), tank.Position, "#136");
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		public void Think_AMountainRangeInTheWay_TheTankGoesRoundIt()
		{
			// A wall of mountains down column 4, open only at the bottom row; the
			// enemy headquarters is behind it, on the top row.
			for (var y = 0; y < 8; y++)
				_board.Set(4, y, "Mountain");
			_board.AddBuilding(BuildingType.Headquarter, _human, 8, 0);
			var tank = _board.AddUnit("Tank", _ai, 3, 0);

			Think();

			Assert.AreEqual(new Point(3, 6), tank.Position, "6 tiles down towards the gap, not across the mountains");
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		public void PlayNextUnit_AMove_HasThePathRoundTheMountains()
		{
			// A wall of mountains down column 4, open only at the bottom row, with the
			// enemy headquarters right behind it.
			for (var y = 0; y < 8; y++)
				_board.Set(4, y, "Mountain");
			_board.AddBuilding(BuildingType.Headquarter, _human, 5, 7);
			var tank = _board.AddUnit("Tank", _ai, 3, 7);

			var step = _ai.PlayNextUnit(_board.Battlefield, _board.Catalog);

			Assert.AreSame(tank, step.Unit);
			Assert.AreEqual(new Point(3, 7), step.From);
			CollectionAssert.AreEqual(
				new[] { new Point(3, 7), new Point(3, 8), new Point(4, 8), new Point(5, 8) },
				step.Path.ToArray());
		}

		[TestMethod]
		public void PlayNextUnit_AUnitThatStaysPut_HasOnlyItsTileAsPath()
		{
			_board.AddUnit("Tank", _ai, 3, 7);

			var step = _ai.PlayNextUnit(_board.Battlefield, _board.Catalog);

			CollectionAssert.AreEqual(new[] { new Point(3, 7) }, step.Path.ToArray());
		}

		[TestMethod]
		public void Think_OnTheEnemyHeadquarters_HeadsBackHome()
		{
			var tank = _board.AddUnit("Tank", _ai, 8, 8);
			_board.AddBuilding(BuildingType.Headquarter, _human, 8, 8);
			_board.AddBuilding(BuildingType.Headquarter, _ai, 0, 8);

			Think();

			Assert.IsTrue(tank.Position.X < 8, "moved towards its own headquarters");
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		public void Think_OnTheEnemyHeadquarters_CutOffFromHome_StillStepsOffIt()
		{
			// Staying would keep the AI's own infantry from capturing it.
			for (var y = 0; y < 9; y++)
				_board.Set(1, y, "Sea");
			var tank = _board.AddUnit("Tank", _ai, 8, 8);
			_board.AddBuilding(BuildingType.Headquarter, _human, 8, 8);
			_board.AddBuilding(BuildingType.Headquarter, _ai, 0, 8);

			Think();

			Assert.AreEqual(new Point(7, 8), tank.Position);
			Assert.IsTrue(tank.Defending);
		}

		[TestMethod]
		public void Think_NothingToDo_Waits()
		{
			var tank = _board.AddUnit("Tank", _ai, 0, 0);

			Think();

			Assert.AreEqual(Point.Zero, tank.Position);
			Assert.IsTrue(tank.Moved);
		}

		// ----- One unit at a time (#22)

		private AIStep PlayNextUnit() => _ai.PlayNextUnit(_board.Battlefield, _board.Catalog);

		[TestMethod]
		public void PlayNextUnit_PlaysOneUnitPerCall_ThenNull()
		{
			var first = _board.AddUnit("Tank", _ai, 0, 0);
			var second = _board.AddUnit("Tank", _ai, 0, 8);
			_ai.StartTurn();

			var step = PlayNextUnit();
			Assert.AreSame(first, step.Unit);
			Assert.IsTrue(first.Moved);
			Assert.IsFalse(second.Moved, "the second unit waits for the next step");

			Assert.AreSame(second, PlayNextUnit().Unit);
			Assert.IsNull(PlayNextUnit());
			Assert.IsNull(PlayNextUnit(), "still null");
		}

		[TestMethod]
		public void PlayNextUnit_ReturnsWhereTheUnitStarted()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, null, 2, 0);
			_ai.StartTurn();

			var step = PlayNextUnit();

			Assert.AreEqual(Point.Zero, step.From);
			Assert.AreEqual(new Point(2, 0), infantry.Position);
		}

		[TestMethod]
		public void PlayNextUnit_SkipsUnitsThatAlreadyMoved()
		{
			var done = _board.AddUnit("Tank", _ai, 0, 0);
			var next = _board.AddUnit("Tank", _ai, 0, 8);
			done.Moved = true;
			_ai.StartTurn();

			Assert.AreSame(next, PlayNextUnit().Unit);
			Assert.IsNull(PlayNextUnit());
		}

		[TestMethod]
		public void PlayNextUnit_AfterAUnitIsDestroyedByItsOwnAttack_PlaysTheNextUnit()
		{
			// A Cruise Missile is used up by attacking, so it leaves the AI's units mid-turn.
			var missile = _board.AddUnit("Cruise Missile", _ai, 4, 4);
			_board.AddUnit("War Tank", _human, 3, 4);
			var tank = _board.AddUnit("Tank", _ai, 0, 8);
			_ai.StartTurn();

			Assert.AreSame(missile, PlayNextUnit().Unit);
			CollectionAssert.DoesNotContain(_ai.Units, missile);
			Assert.AreSame(tank, PlayNextUnit().Unit, "the tank isn't skipped");
			Assert.IsNull(PlayNextUnit());
		}

		[TestMethod]
		public void PlayNextUnit_AfterAnEarlierUnitDies_DoesntSkipTheNextOne()
		{
			// For example cargo that played, then went down with its carrier (#87).
			var first = _board.AddUnit("Tank", _ai, 0, 8);
			var second = _board.AddUnit("Tank", _ai, 2, 8);
			var third = _board.AddUnit("Tank", _ai, 4, 8);
			_ai.StartTurn();
			Assert.AreSame(first, PlayNextUnit().Unit);

			first.Life = 0;
			first.Die();

			Assert.AreSame(second, PlayNextUnit().Unit);
			Assert.AreSame(third, PlayNextUnit().Unit);
			Assert.IsNull(PlayNextUnit());
		}

		[TestMethod]
		public void PlayNextUnit_WithoutStartTurn_PlaysEveryUnit()
		{
			// A game that starts with an AI player doesn't call StartTurn before its first turn.
			var first = _board.AddUnit("Tank", _ai, 0, 8);
			var second = _board.AddUnit("Tank", _ai, 2, 8);

			Assert.AreSame(first, PlayNextUnit().Unit);
			Assert.AreSame(second, PlayNextUnit().Unit);
			Assert.IsNull(PlayNextUnit());
		}

		[TestMethod]
		public void StartTurn_StartsAgainFromTheFirstUnit()
		{
			var first = _board.AddUnit("Tank", _ai, 0, 0);
			_ai.StartTurn();
			PlayNextUnit();
			Assert.IsNull(PlayNextUnit());
			first.Moved = false;

			_ai.StartTurn();

			Assert.AreSame(first, PlayNextUnit().Unit);
		}

		[TestMethod]
		public void FinishTurn_BuysUnits()
		{
			var ai = new PlayerAI(2, 2, 6000);
			var board = new Board(9, 9, _human, ai);
			board.AddBuilding(BuildingType.Factory, ai, 8, 8);
			ai.StartTurn();
			Assert.IsNull(ai.PlayNextUnit(board.Battlefield, board.Catalog));

			ai.FinishTurn(board.Battlefield, board.Catalog);

			var bought = board.Units.Single(u => u.Player == ai);
			Assert.AreEqual(new Point(8, 8), bought.Position);
			Assert.IsTrue(bought.Moved, "new units wait until the next turn");
		}
	}
}
