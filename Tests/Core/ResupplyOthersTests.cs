using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Units that resupply others: the Rig the ones next to it, carriers the ones aboard (#109).</summary>
	[TestClass]
	public class ResupplyOthersTests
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

		/// <summary>A unit that has fired one main weapon shot, at a target that is gone again.</summary>
		private Unit AfterAShot(string type, Player player, int x, int y)
		{
			var unit = _board.AddUnit(type, player, x, y);
			var target = _board.Catalog.Create("Tank", player == _red ? _blue : _red, new Point(x + unit.RangeMin, y));
			unit.Attack(target, _board.Terrains, _board.Buildings, false);
			target.Die();
			Assert.AreEqual(unit.Definition.Ammo - 1, unit.Ammo, type + " used a shot");
			return unit;
		}

		/// <summary>The same, aboard a carrier and so off the map.</summary>
		private Unit AfterAShotAboard(string type, Unit carrier)
		{
			var unit = AfterAShot(type, carrier.Player, carrier.Position.X, carrier.Position.Y);
			_board.Units.Remove(unit);
			unit.Board(carrier);
			return unit;
		}

		[TestMethod]
		public void ARig_ResuppliesTheFourTilesNextToIt_NotTheDiagonalsNorFurther()
		{
			var rig = _board.AddUnit("Rig", _red, 4, 4);

			for (var y = 2; y <= 6; ++y)
				for (var x = 2; x <= 6; ++x)
				{
					if (x == 4 && y == 4)
						continue;
					var tank = AfterAShot("Tank", _red, x, y);

					rig.ResupplyOthers(_board.Units);

					var nextTo = x == 4 && (y == 3 || y == 5) || y == 4 && (x == 3 || x == 5);
					Assert.AreEqual(nextTo ? 6 : 5, tank.Ammo, $"tile ({x}, {y})");
					_board.Units.Remove(tank);
				}
		}

		[TestMethod]
		[DataRow("Mech")]
		[DataRow("Artillery")]
		[DataRow("Submarine")]
		[DataRow("Battle Copter")]
		[DataRow("Seaplane")]
		public void ARig_ResuppliesEveryType_WithoutHealing(string type)
		{
			var rig = _board.AddUnit("Rig", _red, 4, 4);
			var unit = AfterAShot(type, _red, 4, 5);
			unit.Life = 50;

			rig.ResupplyOthers(_board.Units);

			Assert.AreEqual(unit.Definition.Ammo, unit.Ammo);
			Assert.AreEqual(50, unit.Life);
		}

		[TestMethod]
		public void ARig_DoesNotResupplyOtherPlayersUnits()
		{
			var rig = _board.AddUnit("Rig", _red, 4, 4);
			var enemy = AfterAShot("Tank", _blue, 4, 5);

			rig.ResupplyOthers(_board.Units);

			Assert.AreEqual(5, enemy.Ammo);
		}

		[TestMethod]
		[DataRow("Rig", "Mech")]
		[DataRow("Recon", "Mech")]
		[DataRow("Lander", "Tank")]
		[DataRow("Transport Copter", "Artillery")]
		[DataRow("Carrier", "Battle Copter")]
		public void EveryCarrier_ResuppliesTheUnitsAboard_WithoutHealing(string carrierType, string type)
		{
			var carrier = _board.AddUnit(carrierType, _red, 4, 4);
			var aboard = AfterAShotAboard(type, carrier);
			aboard.Life = 50;

			carrier.ResupplyOthers(_board.Units);

			Assert.AreEqual(aboard.Definition.Ammo, aboard.Ammo);
			Assert.AreEqual(50, aboard.Life);
		}

		[TestMethod]
		public void ACarrierOtherThanTheRig_DoesNotResupplyTheUnitsNextToIt()
		{
			var lander = _board.AddUnit("Lander", _red, 4, 4);
			var tank = AfterAShot("Tank", _red, 4, 5);

			lander.ResupplyOthers(_board.Units);

			Assert.AreEqual(5, tank.Ammo);
		}

		[TestMethod]
		public void ARig_DoesNotResupplyTheUnitsAboardACarrierNextToIt()
		{
			// The carrier does that itself, on the same turn.
			var rig = _board.AddUnit("Rig", _red, 4, 4);
			var aboard = AfterAShotAboard("Mech", _board.AddUnit("Recon", _red, 4, 5));

			rig.ResupplyOthers(_board.Units);

			Assert.AreEqual(2, aboard.Ammo);
		}
	}
}
