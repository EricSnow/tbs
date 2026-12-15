using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>The Cruise Missile: a one-shot Bomber that any armed unit destroys (#52).</summary>
	[TestClass]
	public class CruiseMissileTests
	{
		private const string Missile = "Cruise Missile";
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

		// ----- Data (#53)

		[TestMethod]
		public void UnitsXml_HasTheCruiseMissile()
		{
			var missile = _board.Catalog.Definition(Missile);

			Assert.AreEqual(14500, missile.Price);
			Assert.AreEqual(10, missile.MovementDistance);
			Assert.AreEqual(MoveType.Air, missile.MovementType);
			Assert.AreEqual(UnitType.Air, missile.UnitType);
			Assert.AreEqual(Weapon.CruiseMissile, missile.MainWeapon);
			Assert.AreEqual(Weapon.None, missile.SecondaryWeapon);
			Assert.AreEqual(1, missile.Ammo);
			Assert.AreEqual(1, missile.AttackRangeMin);
			Assert.AreEqual(1, missile.AttackRangeMax);
			Assert.AreEqual(99, missile.Gas);
			Assert.AreEqual(3, missile.Vision);
			Assert.IsFalse(missile.CanCapture);
			Assert.AreEqual(BuildingType.Factory, missile.Building);
			Assert.IsTrue(missile.DestroyedAfterAttacking);
			Assert.IsTrue(missile.DestroyedWhenAttacked);
		}

		[TestMethod]
		public void UnitsXml_OnlyTheSubmarineCarriesIt_FourAtMost()
		{
			CollectionAssert.AreEqual(
				new[] { "Submarine" },
				_board.Catalog.Types.Where(t => _board.Catalog.Definition(t).CanCarryType(Missile)).ToArray());
			Assert.AreEqual(1, _board.Catalog.Definition(Missile).CarrySize);
			Assert.AreEqual(4, _board.Catalog.Definition("Submarine").CarryCapacity);
		}

		[TestMethod]
		public void Submarine_TakesFourMissiles_ThenHasNoRoom()
		{
			_board.Set(4, 4, "Sea");
			var submarine = _board.AddUnit("Submarine", _red, 4, 4);
			for (var i = 0; i < 4; ++i)
				_board.AddUnit(Missile, _red, 4, 4).Board(submarine);

			Assert.AreEqual(BoardCheck.NoRoom, _board.AddUnit(Missile, _red, 5, 4).CanBoard(submarine));
			Assert.AreEqual(BoardCheck.NotCarried, _board.AddUnit("Bomber", _red, 3, 4).CanBoard(submarine));
		}

		[TestMethod]
		public void Submarine_DropsMissilesAroundIt_EvenOverWater()
		{
			for (var y = 0; y < 9; ++y)
				for (var x = 0; x < 9; ++x)
					_board.Set(x, y, "Sea");
			var submarine = _board.AddUnit("Submarine", _red, 4, 4);
			var missile = _board.AddUnit(Missile, _red, 4, 4);
			missile.Board(submarine);

			Assert.AreEqual(new Vector2(3, 3), submarine.PlanDrop(submarine.Position, _board.Terrains, _board.Units).Single().Tile);
		}

		[TestMethod]
		public void UnitsXml_OtherUnitsKeepTheirUsualRules()
		{
			foreach (var type in _board.Catalog.Types.Where(t => t != Missile))
			{
				Assert.IsFalse(_board.Catalog.Definition(type).DestroyedAfterAttacking, type);
				Assert.IsFalse(_board.Catalog.Definition(type).DestroyedWhenAttacked, type);
			}
		}

		[TestMethod]
		public void IsBuiltAtTheFactory()
		{
			Assert.AreEqual(14500, _board.Catalog.GetPrices(BuildingType.Factory)[Missile]);
			Assert.IsFalse(_board.Catalog.GetPrices(BuildingType.Airport).ContainsKey(Missile));
		}

		[TestMethod]
		public void DamageChart_ItHitsGroundAndSeaLikeTheBomber_AndAircraftLikeTheFighter()
		{
			var aircraft = new[] { "Fighter", "Bomber", "Seaplane", "Duster", "Battle Copter", "Transport Copter" };
			foreach (var defender in _board.Catalog.Types.Where(t => t != Missile))
			{
				var like = aircraft.Contains(defender) ? "Fighter" : "Bomber";
				Assert.AreEqual(_board.Catalog.BaseDamage(like, defender), _board.Catalog.BaseDamage(Missile, defender), defender);
				Assert.IsTrue(_board.Catalog.BaseDamage(Missile, defender) > 0, defender);
			}
		}

		[TestMethod]
		public void Definition_UnknownType_IsNull()
		{
			Assert.IsNull(_board.Catalog.Definition("Dragon"));
			Assert.IsNull(_board.Catalog.Definition(null));
		}

		// ----- Destroyed after its first attack (#54)

		[TestMethod]
		public void Attack_DamagesLikeABomber_ThenTheMissileIsGone()
		{
			var missile = _board.AddUnit(Missile, _red, 4, 4);
			var tank = _board.AddUnit("Tank", _blue, 5, 4);
			var expected = _board.AddUnit("Bomber", _red, 0, 0).Damage(tank, _board.Terrains, _board.Buildings);

			missile.Attack(tank, _board.Terrains, _board.Buildings);

			Assert.AreEqual(100 - expected, tank.Life);
			Assert.AreEqual(0, missile.Life);
			CollectionAssert.DoesNotContain(_red.Units, missile);
		}

		[TestMethod]
		public void Attack_TheTargetDoesntFireBack()
		{
			var missile = _board.AddUnit(Missile, _red, 4, 4);
			var antiAir = _board.AddUnit("Anti-Air", _blue, 5, 4);

			missile.Attack(antiAir, _board.Terrains, _board.Buildings);

			Assert.IsTrue(antiAir.Life < 100);
			CollectionAssert.DoesNotContain(_red.Units, missile);
		}

		[TestMethod]
		public void Attack_OutOfRange_DoesNothing()
		{
			var missile = _board.AddUnit(Missile, _red, 0, 0);
			var tank = _board.AddUnit("Tank", _blue, 5, 4);

			missile.Attack(tank, _board.Terrains, _board.Buildings);

			Assert.AreEqual(100, tank.Life);
			Assert.AreEqual(100, missile.Life);
		}

		[TestMethod]
		public void MovingAndDefending_DontUseItUp()
		{
			var missile = _board.AddUnit(Missile, _red, 0, 0);

			missile.Move(new Vector2(8, 2));
			missile.Defend();

			Assert.AreEqual(100, missile.Life);
			CollectionAssert.Contains(_red.Units, missile);
		}

		[TestMethod]
		public void Execute_Attack_TakesTheMissileOffTheMap()
		{
			var missile = _board.AddUnit(Missile, _red, 0, 0);
			var tank = _board.AddUnit("War Tank", _blue, 1, 0);
			var session = _board.Session();
			session.Select(missile);

			session.Execute(GameSession.ContextDirectAttack, GameSession.ActionAttack, new Vector2(1, 0));

			CollectionAssert.DoesNotContain(session.Units, missile);
			CollectionAssert.Contains(session.Units, tank);
			Assert.IsTrue(tank.Life < 100);
		}

		// ----- Destroyed by any attack, without firing back (#55)

		[TestMethod]
		[DataRow("Tank")]
		[DataRow("Infantry")]
		[DataRow("Anti-Air")]
		[DataRow("Fighter")]
		[DataRow("Battleship")]
		public void Attacked_ByAnyArmedUnit_IsDestroyedWithoutFiringBack(string attacker)
		{
			var missile = _board.AddUnit(Missile, _blue, 4, 4);
			var unit = _board.AddUnit(attacker, _red, attacker == "Battleship" ? 7 : 5, 4);

			unit.Attack(missile, _board.Terrains, _board.Buildings);

			Assert.AreEqual(0, missile.Life);
			CollectionAssert.DoesNotContain(_blue.Units, missile);
			Assert.AreEqual(100, unit.Life);
		}

		[TestMethod]
		public void Attacked_ByAnUnarmedUnit_NothingHappens()
		{
			var missile = _board.AddUnit(Missile, _blue, 4, 4);
			var copter = _board.AddUnit("Transport Copter", _red, 5, 4);

			copter.Attack(missile, _board.Terrains, _board.Buildings);

			Assert.AreEqual(100, missile.Life);
			Assert.AreEqual(100, copter.Life);
			Assert.AreEqual(1, missile.Ammo, "it doesn't fire back");
			CollectionAssert.Contains(_blue.Units, missile);
		}

		[TestMethod]
		public void Damage_ByAnArmedUnit_IsAllItsLife()
		{
			var missile = _board.AddUnit(Missile, _blue, 4, 4);
			missile.Life = 60;

			Assert.AreEqual(60, _board.AddUnit("Infantry", _red, 5, 4).Damage(missile, _board.Terrains, _board.Buildings));
			Assert.AreEqual(0, _board.AddUnit("Transport Copter", _red, 3, 4).Damage(missile, _board.Terrains, _board.Buildings));
		}

		[TestMethod]
		public void Attack_ByAMissileOnAMissile_BothAreGone()
		{
			var red = _board.AddUnit(Missile, _red, 4, 4);
			var blue = _board.AddUnit(Missile, _blue, 5, 4);

			red.Attack(blue, _board.Terrains, _board.Buildings);

			CollectionAssert.DoesNotContain(_red.Units, red);
			CollectionAssert.DoesNotContain(_blue.Units, blue);
		}

		// ----- AI (#56)

		[TestMethod]
		public void Toughness_ItTakesOneHit()
		{
			Assert.AreEqual(1, AIPurchasing.Toughness(Missile, _board.Catalog));
		}

		[TestMethod]
		public void AttackScore_OtherUnits_IsTheirDamage()
		{
			var tank = _board.AddUnit("Tank", _red, 4, 4);
			var infantry = _board.AddUnit("Infantry", _blue, 5, 4);

			Assert.AreEqual(tank.Damage(infantry, _board.Terrains, _board.Buildings), PlayerAI.AttackScore(tank, infantry, _board.Terrains, _board.Buildings));
		}

		[TestMethod]
		public void AttackScore_Missile_IsTheValueItDestroys()
		{
			var missile = _board.AddUnit(Missile, _red, 4, 4);
			var tank = _board.AddUnit("War Tank", _blue, 5, 4);
			var damage = missile.Damage(tank, _board.Terrains, _board.Buildings);

			Assert.AreEqual(System.Math.Min(damage, 100) * tank.Price / 100, PlayerAI.AttackScore(missile, tank, _board.Terrains, _board.Buildings));
		}

		[TestMethod]
		public void AttackScore_Missile_OnACheapTarget_IsZero()
		{
			var missile = _board.AddUnit(Missile, _red, 4, 4);

			Assert.AreEqual(0, PlayerAI.AttackScore(missile, _board.AddUnit("Infantry", _blue, 5, 4), _board.Terrains, _board.Buildings));
			Assert.AreEqual(0, PlayerAI.AttackScore(missile, _board.AddUnit("Tank", _blue, 3, 4), _board.Terrains, _board.Buildings), "7,000: under half of 14,500");
		}

		[TestMethod]
		public void Think_FiresTheMissileAtTheValuableTarget()
		{
			var ai = new PlayerAI(3, 3);
			var board = new Board(9, 9, _red, ai);
			var missile = board.AddUnit(Missile, ai, 4, 4);
			var infantry = board.AddUnit("Infantry", _red, 5, 4);
			var warTank = board.AddUnit("War Tank", _red, 3, 4);

			ai.Think(board.Terrains, board.Buildings, board.Units, board.Catalog);

			Assert.IsTrue(warTank.Life < 100);
			Assert.AreEqual(100, infantry.Life);
			CollectionAssert.DoesNotContain(ai.Units, missile);
			CollectionAssert.DoesNotContain(board.Units, missile);
		}

		[TestMethod]
		public void Think_KeepsTheMissileWhenOnlyCheapTargetsAreNear()
		{
			var ai = new PlayerAI(3, 3);
			var board = new Board(9, 9, _red, ai);
			var missile = board.AddUnit(Missile, ai, 4, 4);
			var infantry = board.AddUnit("Infantry", _red, 5, 4);

			ai.Think(board.Terrains, board.Buildings, board.Units, board.Catalog);

			Assert.AreEqual(100, infantry.Life);
			CollectionAssert.Contains(ai.Units, missile);
		}
	}
}
