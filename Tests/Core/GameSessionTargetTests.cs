using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>The player can only attack enemies that the selected unit can hurt (#112).</summary>
	[TestClass]
	public class GameSessionTargetTests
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

		[TestMethod]
		[DataRow("Fighter", "Tank", 1)]
		[DataRow("Fighter", "Anti-Air", 3, DisplayName = "Fighter, Anti-Air it would have to move to")]
		[DataRow("Infantry", "Bomber", 1)]
		[DataRow("Artillery", "Fighter", 2, DisplayName = "Artillery, Fighter in its indirect range")]
		public void AnEnemyTheUnitCantHurt_IsInRangeButNotATarget(string type, string enemyType, int distance)
		{
			var unit = _board.AddUnit(type, _red, 0, 0);
			_board.AddUnit(enemyType, _blue, distance, 0);

			AssertCantAttack(Select(unit), distance, 0);
		}

		[TestMethod]
		public void AUnitOutOfAmmoWithoutASecondaryWeapon_HasNoTargets()
		{
			var gunboat = _board.AddUnit("Gunboat", _red, 0, 0);
			var enemy = _board.AddUnit("Cruiser", _blue, 1, 0);
			Assert.AreEqual(2, Select(gunboat).AvailableAttacks[0, 1], "a target while it has ammo");

			gunboat.Attack(enemy, _board.Terrains, _board.Buildings, false);

			Assert.AreEqual(0, gunboat.Ammo);
			AssertCantAttack(Select(gunboat), 1, 0);
		}

		[TestMethod]
		public void OnlyTheEnemiesTheUnitCanHurt_AreTargets()
		{
			var fighter = _board.AddUnit("Fighter", _red, 4, 4);
			_board.AddUnit("Tank", _blue, 5, 4);
			_board.AddUnit("Bomber", _blue, 4, 5);
			var session = Select(fighter);

			AssertCantAttack(session, 5, 4);
			Assert.AreEqual(2, session.AvailableAttacks[5, 4]);
			CollectionAssert.Contains(session.MenuForSelectedUnit(new Point(4, 5)).Actions.ToList(), GameSession.ActionAttack);
		}

		[TestMethod]
		public void ACruiseMissile_IsATargetForAnyArmedUnit()
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Cruise Missile", _blue, 1, 0);

			Assert.AreEqual(2, Select(infantry).AvailableAttacks[0, 1], "destroyed by any attack, though the chart says \"-\"");
		}

		[TestMethod]
		public void ANearlyDestroyedUnit_KeepsTheTargetsItWouldDoNoDamageTo()
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			var tank = _board.AddUnit("War Tank", _blue, 1, 0);
			infantry.Life = 1;

			Assert.AreEqual(0, infantry.Damage(tank, _board.Terrains, _board.Buildings), "rounded down");
			Assert.AreEqual(2, Select(infantry).AvailableAttacks[0, 1]);
		}

		private GameSession Select(Unit unit)
		{
			var session = _board.Session();
			session.Select(unit);
			return session;
		}

		/// <summary>Checks that an enemy is in range, but not highlighted, and that clicking it offers nothing.</summary>
		private static void AssertCantAttack(GameSession session, int x, int y)
		{
			var tile = new Point(x, y);
			Assert.AreEqual(1, session.AvailableAttacks[y, x], "in range, but not a target");
			Assert.IsNull(session.MenuForSelectedUnit(tile));
			Assert.IsNull(session.ForecastAt(tile));
		}
	}
}
