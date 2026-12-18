using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.AI;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>The computer treats its allies as friends (#127). The AI and its ally are Cobras; the enemy is alone.</summary>
	[TestClass]
	public class TeamAITests
	{
		private Player _ally;
		private PlayerAI _ai;
		private Player _enemy;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_ally = new Player(1, 1) { Team = Team.Cobras };
			_ai = new PlayerAI(2, 2) { Team = Team.Cobras };
			_enemy = new Player(3, 3);
			_board = new Board(12, 12, _ally, _ai, _enemy);
		}

		private void Think() => _ai.Think(_board.Terrains, _board.Buildings, _board.Units, _board.Catalog);

		// ---- Targets ----

		[TestMethod]
		public void AnAllysUnit_IsntAttacked()
		{
			var tank = _board.AddUnit("Tank", _ai, 4, 4);
			var ally = _board.AddUnit("Infantry", _ally, 5, 4);

			Think();

			Assert.AreEqual(Unit.MaxLife, ally.Life);
			Assert.AreEqual(Unit.MaxLife, tank.Life);
		}

		[TestMethod]
		public void AnEnemyBesideAnAlly_IsAttacked()
		{
			_board.AddUnit("Tank", _ai, 4, 4);
			var ally = _board.AddUnit("Infantry", _ally, 5, 4);
			var enemy = _board.AddUnit("Tank", _enemy, 3, 4);

			Think();

			Assert.AreEqual(Unit.MaxLife, ally.Life, "though a tank hurts infantry more");
			Assert.IsTrue(enemy.Life < Unit.MaxLife);
		}

		[TestMethod]
		public void AnAllysUnit_IsNoThreat()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			var tank = _board.AddUnit("Tank", _ally, 2, 0);

			Assert.IsFalse(Threatened(infantry));

			tank.Player.Team = Team.None;
			Assert.IsTrue(Threatened(infantry), "once they aren't allies");
		}

		private bool Threatened(Unit unit) =>
			AICapture.Threatened(unit, unit.Position, _board.Terrains, _board.Buildings, _board.Units);

		// ---- Captures ----

		[TestMethod]
		public void AnAllysBuildingInReach_IsLeftAlone_ForAnEnemysOne()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 4, 4);
			var enemys = _board.AddBuilding(BuildingType.City, _enemy, 4, 3);
			var allys = _board.AddBuilding(BuildingType.City, _ally, 4, 5);

			Think();

			Assert.AreSame(_ally, allys.Player, "the last one in reach, which the AI would otherwise pick");
			Assert.IsNull(enemys.Player);
			Assert.AreEqual(enemys.Position, infantry.Position);
		}

		[TestMethod]
		public void StandingOnAnAllysBuilding_ItMovesOnToAnEnemys()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 4, 4);
			var allys = _board.AddBuilding(BuildingType.City, _ally, 4, 4);
			var enemys = _board.AddBuilding(BuildingType.City, _enemy, 4, 6);

			Think();

			Assert.AreSame(_ally, allys.Player);
			Assert.AreEqual(enemys.Position, infantry.Position);
		}

		[TestMethod]
		public void HeadingForABuilding_SkipsAnAllysAndTheOneAnAllyStandsOn()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, _ally, 4, 0);
			_board.AddBuilding(BuildingType.City, null, 5, 0);
			_board.AddUnit("Infantry", _ally, 5, 0);
			var free = _board.AddBuilding(BuildingType.City, null, 0, 8);

			var plan = AICapture.PlanTowardsABuilding(infantry, _board.Terrains, _board.Buildings, _board.Units, new HashSet<Building>());

			Assert.AreSame(free, plan.Target);
		}

		// ---- Transport ----

		[TestMethod]
		public void NeedsLift_AnAllysBuildingNearbyDoesntCount()
		{
			var infantry = _board.AddUnit("Infantry", _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, _ally, 1, 0);
			Assert.IsFalse(NeedsLift(infantry), "nothing to capture");

			_board.AddBuilding(BuildingType.City, _enemy, 11, 11);
			Assert.IsTrue(NeedsLift(infantry), "the enemy's is too far to walk to");
		}

		private bool NeedsLift(Unit unit) => AITransport.NeedsLift(unit, _board.Terrains, _board.Buildings, _board.Units);

		// ---- The march on a headquarters ----

		[TestMethod]
		public void TheMarch_GoesToTheEnemysHeadquarters_NotTheAllys()
		{
			var tank = _board.AddUnit("Tank", _ai, 5, 6);
			_board.AddBuilding(BuildingType.Headquarter, _enemy, 5, 0);
			_board.AddBuilding(BuildingType.Headquarter, _ally, 5, 11);

			Think();

			Assert.AreEqual(5, tank.Position.X);
			Assert.IsTrue(tank.Position.Y < 6, $"north, to the enemy's, though the ally's is found last: {tank.Position}");
		}

		[TestMethod]
		public void AnAllysHeadquartersTurnedNeutral_IsLeftForTheAlly()
		{
			var hq = _board.AddBuilding(BuildingType.Headquarter, _ally, 4, 4);
			hq.Capture(_board.AddUnit("Infantry", _enemy, 11, 11));
			_board.AddUnit("Infantry", _ai, 4, 5);

			Think();

			Assert.IsNull(hq.Player);
			Assert.IsFalse(_ally.Defeated);
		}

		// ---- Purchases ----

		[TestMethod]
		public void Purchases_DontCountAnAllyAmongTheEnemies()
		{
			var factory = _board.AddBuilding(BuildingType.Factory, _ai, 0, 0);
			_board.AddBuilding(BuildingType.City, _ally, 1, 0);
			_board.AddBuilding(BuildingType.City, _enemy, 2, 0);
			_board.AddBuilding(BuildingType.City, null, 3, 0);
			_board.AddUnit("Infantry", _ally, 5, 5);
			_board.AddUnit("Fighter", _ally, 5, 6);
			_board.AddUnit("Tank", _enemy, 8, 8);

			var request = AIPurchasing.RequestFor(_ai, new[] { factory }, _board.Buildings, _board.Units, AIPurchasing.Options(_board.Catalog));

			Assert.AreEqual(new UnitCounts(1, 0, 0), request.Enemies, "only the enemy's tank");
			Assert.IsFalse(request.EnemyCanCapture, "the infantry is the ally's");
			Assert.AreEqual(UnitCounts.None, request.Own, "an ally's units aren't its own either");
			Assert.AreEqual(2, request.CapturableBuildings, "the enemy's and the neutral city");
		}

		// ---- A whole game ----

		[TestMethod]
		public void AlliedAIs_PlayAGameWithoutHurtingEachOther()
		{
			// The enemy is out of reach across the sea, so any damage would come from an ally.
			var human = new Player(1, 1);
			var ai = new PlayerAI(2, 2, 20000) { Team = Team.Bears };
			var ally = new PlayerAI(3, 3, 20000) { Team = Team.Bears };
			var board = new Board(12, 8, human, ai, ally);
			for (var y = 0; y < 8; ++y)
				board.Set(8, y, "Sea").Set(9, y, "Sea").Set(10, y, "Sea");
			board.AddUnit("Infantry", human, 11, 7);
			board.AddBuilding(BuildingType.Factory, human, 11, 0);
			var buildings = new[]
			{
				board.AddBuilding(BuildingType.Headquarter, ai, 0, 0), board.AddBuilding(BuildingType.Factory, ai, 1, 1),
				board.AddBuilding(BuildingType.Headquarter, ally, 0, 7), board.AddBuilding(BuildingType.Factory, ally, 1, 6),
			};
			var owners = buildings.Select(b => b.Player).ToList();
			var session = board.Session();

			for (var day = 0; day < 8; ++day)
				session.EndTurn();

			Assert.IsFalse(session.IsGameOver);
			Assert.IsTrue(ai.Units.Count > 0 && ally.Units.Count > 0);
			Assert.IsTrue(session.Units.All(u => u.Life == Unit.MaxLife));
			CollectionAssert.AreEqual(owners, buildings.Select(b => b.Player).ToList());
		}
	}
}
