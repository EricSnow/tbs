using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// Terrain defence (#85): each defence star of the defender's tile takes off 10% of
	/// the damage per tenth of its life left. Buildings give 4 stars; air units get none.
	/// Infantry against infantry does 55 before defence.
	/// </summary>
	[TestClass]
	public class TerrainDefenseTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(6, 6, _red, _blue);
		}

		private int InfantryDamageOn(string terrain)
		{
			var attacker = _board.AddUnit("Infantry", _red, 0, 0);
			var defender = _board.AddUnit("Infantry", _blue, 1, 0);
			_board.Set(1, 0, terrain);
			return attacker.Damage(defender, _board.Terrains, _board.Buildings);
		}

		[TestMethod]
		[DataRow("Road", 55, DisplayName = "Road, no star: full damage")]
		[DataRow("Plains", 49, DisplayName = "Plains, 1 star: 55 × 0.9 = 49.5")]
		[DataRow("Wood", 38, DisplayName = "Wood, 3 stars: 55 × 0.7 = 38.5")]
		[DataRow("Mountain", 33, DisplayName = "Mountain, 4 stars: 55 × 0.6")]
		public void Damage_IsCutByTheDefendersTerrain(string terrain, int expected)
		{
			Assert.AreEqual(expected, InfantryDamageOn(terrain));
		}

		[TestMethod]
		public void Damage_OnABuilding_UsesTheBuildingsFourStars_NotTheTerrains()
		{
			var attacker = _board.AddUnit("Infantry", _red, 0, 0);
			var onHq = _board.AddUnit("Infantry", _blue, 1, 0);
			var onCity = _board.AddUnit("Infantry", _blue, 0, 1);
			_board.Set(1, 0, "Road").Set(0, 1, "Road");
			_board.AddBuilding(BuildingType.Headquarter, _blue, 1, 0);
			_board.AddBuilding(BuildingType.City, null, 0, 1);

			Assert.AreEqual(33, attacker.Damage(onHq, _board.Terrains, _board.Buildings), "55 × 0.6");
			Assert.AreEqual(33, attacker.Damage(onCity, _board.Terrains, _board.Buildings), "neutral buildings too");
		}

		[TestMethod]
		public void Damage_DefenceCountsLessForADamagedDefender()
		{
			var attacker = _board.AddUnit("Infantry", _red, 0, 0);
			var defender = _board.AddUnit("Infantry", _blue, 1, 0);
			_board.Set(1, 0, "Wood");
			defender.Life = 45; // shows as 5

			Assert.AreEqual(46, attacker.Damage(defender, _board.Terrains, _board.Buildings), "55 × (1 - 3 × 5%) = 46.75");
		}

		[TestMethod]
		public void Damage_ToAirUnits_IgnoresTerrainAndBuildings()
		{
			// Infantry does 8 to a Battle Copter before defence; one star would make it 7.
			var attacker = _board.AddUnit("Infantry", _red, 2, 2);
			var overRoad = _board.AddUnit("Battle Copter", _blue, 1, 2);
			var overMountain = _board.AddUnit("Battle Copter", _blue, 3, 2);
			var overAirport = _board.AddUnit("Battle Copter", _blue, 2, 1);
			_board.Set(1, 2, "Road").Set(3, 2, "Mountain");
			_board.AddBuilding(BuildingType.Airport, _blue, 2, 1);

			Assert.AreEqual(8, attacker.Damage(overRoad, _board.Terrains, _board.Buildings));
			Assert.AreEqual(8, attacker.Damage(overMountain, _board.Terrains, _board.Buildings));
			Assert.AreEqual(8, attacker.Damage(overAirport, _board.Terrains, _board.Buildings));
		}

		[TestMethod]
		public void Damage_ToADefendingUnit_AddsTheDefendBonusOnTop()
		{
			var attacker = _board.AddUnit("Infantry", _red, 0, 0);
			var defender = _board.AddUnit("Infantry", _blue, 1, 0);
			_board.Set(1, 0, "Wood");
			defender.Defend();

			Assert.AreEqual(34, attacker.Damage(defender, _board.Terrains, _board.Buildings), "55 × 0.7 × 0.9 = 34.65");
		}

		[TestMethod]
		public void Attack_TheCounterattackIsCutByTheAttackersOwnTile()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			var enemy = _board.AddUnit("Tank", _blue, 1, 0);
			_board.Set(0, 0, "Wood").Set(1, 0, "Road");

			tank.Attack(enemy, _board.Terrains, _board.Buildings);

			Assert.AreEqual(45, enemy.Life, "55 in the open");
			Assert.AreEqual(81, tank.Life, "countered at 5 hit points in a wood: 55 × 0.5 × 0.7 = 19.25");
		}

		[TestMethod]
		public void DefenseStars_AreTheBuildingsThenTheTerrains_AndNoneForAirUnits()
		{
			var inWood = _board.AddUnit("Infantry", _red, 0, 0);
			var inCity = _board.AddUnit("Infantry", _red, 1, 0);
			var copter = _board.AddUnit("Battle Copter", _red, 2, 0);
			var fighter = _board.AddUnit("Fighter", _red, 3, 0);
			_board.Set(0, 0, "Wood").Set(2, 0, "Mountain").Set(3, 0, "Wood");
			_board.AddBuilding(BuildingType.City, _red, 1, 0);

			Assert.AreEqual(3, inWood.DefenseStars(_board.Terrains, _board.Buildings));
			Assert.AreEqual(4, inCity.DefenseStars(_board.Terrains, _board.Buildings));
			Assert.AreEqual(0, copter.DefenseStars(_board.Terrains, _board.Buildings));
			Assert.AreEqual(0, fighter.DefenseStars(_board.Terrains, _board.Buildings));
		}
	}
}
