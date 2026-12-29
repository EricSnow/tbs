using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;

namespace TBS.Tests.Core
{
	/// <summary>What a side sees in a fog-of-war game (#185).</summary>
	[TestClass]
	public class VisibilityTests
	{
		private Player _red;
		private Player _blue;
		private Player _green;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_green = new Player(3, 3);
			_board = new Board(12, 12, _red, _blue, _green);
		}

		private Visibility RedSees() => new Visibility(_board.Battlefield, _red);

		[TestMethod]
		[DataRow(5, 5, true, DisplayName = "its own tile")]
		[DataRow(7, 5, true, DisplayName = "two tiles away in a line")]
		[DataRow(6, 6, true, DisplayName = "one tile diagonally, which counts as two")]
		[DataRow(8, 5, false, DisplayName = "three tiles away in a line")]
		[DataRow(7, 6, false, DisplayName = "two across and one down, three steps")]
		[DataRow(5, 3, true, DisplayName = "two tiles up")]
		public void Sees_TilesWithinVision_CountedLikeAttackRange(int x, int y, bool expected)
		{
			_board.AddUnit("Infantry", _red, 5, 5); // vision 2

			Assert.AreEqual(expected, RedSees().Sees(new Point(x, y)));
		}

		[TestMethod]
		public void Sees_FurtherWithMoreVision()
		{
			_board.AddUnit("Recon", _red, 5, 5); // vision 5

			var sight = RedSees();

			Assert.IsTrue(sight.Sees(new Point(10, 5)));
			Assert.IsTrue(sight.Sees(new Point(7, 8)));
			Assert.IsFalse(sight.Sees(new Point(11, 5)));
			Assert.IsFalse(sight.Sees(new Point(8, 8)));
		}

		[TestMethod]
		public void Sees_NothingWithoutUnitsOrBuildings()
		{
			_board.AddUnit("Recon", _blue, 5, 5);

			Assert.IsFalse(RedSees().Sees(new Point(5, 5)));
		}

		[TestMethod]
		[DataRow(-1, 0, DisplayName = "left of the map")]
		[DataRow(0, -1, DisplayName = "above the map")]
		[DataRow(12, 11, DisplayName = "right of the map")]
		[DataRow(11, 12, DisplayName = "below the map")]
		public void Sees_NoTileOffTheMap(int x, int y)
		{
			_board.AddUnit("Recon", _red, 0, 0);
			_board.AddUnit("Recon", _red, 11, 11);

			Assert.IsFalse(RedSees().Sees(new Point(x, y)));
		}

		[TestMethod]
		public void Sees_UpToTheMapsEdges_FromACorner()
		{
			_board.AddUnit("Recon", _red, 0, 0);

			var sight = RedSees();

			Assert.IsTrue(sight.Sees(new Point(5, 0)));
			Assert.IsTrue(sight.Sees(new Point(0, 5)));
			Assert.IsFalse(sight.Sees(new Point(3, 3)));
		}

		[TestMethod]
		public void Sees_ItsOwnBuildingsTiles_ButNotAroundThem()
		{
			_board.AddBuilding(BuildingType.City, _red, 3, 3);
			_board.AddBuilding(BuildingType.City, _blue, 8, 8);
			_board.AddBuilding(BuildingType.City, null, 9, 9);

			var sight = RedSees();

			Assert.IsTrue(sight.Sees(new Point(3, 3)));
			Assert.IsFalse(sight.Sees(new Point(4, 3)), "next to it");
			Assert.IsFalse(sight.Sees(new Point(8, 8)), "an enemy's building");
			Assert.IsFalse(sight.Sees(new Point(9, 9)), "a neutral building");
		}

		[TestMethod]
		public void Sees_WhatAlliesSee()
		{
			_red.Team = Team.Eagles;
			_blue.Team = Team.Eagles;
			_board.AddUnit("Infantry", _blue, 9, 9);
			_board.AddBuilding(BuildingType.City, _blue, 1, 1);
			_board.AddUnit("Infantry", _green, 2, 9);

			var sight = RedSees();

			Assert.IsTrue(sight.Sees(new Point(9, 10)), "an ally's unit sees for them");
			Assert.IsTrue(sight.Sees(new Point(1, 1)), "an ally's building too");
			Assert.IsFalse(sight.Sees(new Point(2, 9)), "an enemy's unit doesn't");
		}

		[TestMethod]
		public void Sees_TheirOwnAndAlliesUnits_Always()
		{
			_red.Team = Team.Eagles;
			_blue.Team = Team.Eagles;
			_board.Set(5, 5, "Wood");
			var own = _board.AddUnit("Infantry", _red, 5, 5);
			var ally = _board.AddUnit("Infantry", _blue, 10, 10);

			var sight = RedSees();

			Assert.IsTrue(sight.Sees(own));
			Assert.IsTrue(sight.Sees(ally));
		}

		[TestMethod]
		public void Sees_AnEnemyInSight_ButNotOneOutOfSight()
		{
			_board.AddUnit("Infantry", _red, 5, 5);
			var near = _board.AddUnit("Infantry", _blue, 7, 5);
			var far = _board.AddUnit("Infantry", _blue, 8, 5);

			var sight = RedSees();

			Assert.IsTrue(sight.Sees(near));
			Assert.IsFalse(sight.Sees(far));
		}

		[TestMethod]
		[DataRow("Wood")]
		[DataRow("Ruins")]
		public void Sees_AnEnemyOnHidingTerrain_OnlyFromTheNextTile(string terrain)
		{
			_board.Set(7, 5, terrain);
			var scout = _board.AddUnit("Recon", _red, 5, 5);
			var hidden = _board.AddUnit("Infantry", _blue, 7, 5);

			Assert.IsFalse(RedSees().Sees(hidden), "from two tiles away");

			scout.Move(new Point(6, 5), 0);
			Assert.IsTrue(RedSees().Sees(hidden), "from the next tile");
		}

		[TestMethod]
		public void Sees_AnEnemyOnHidingTerrain_NotFromADiagonalTile()
		{
			_board.Set(7, 5, "Wood");
			_board.AddUnit("Recon", _red, 6, 6);
			var hidden = _board.AddUnit("Infantry", _blue, 7, 5);

			Assert.IsFalse(RedSees().Sees(hidden));
		}

		[TestMethod]
		[DataRow("Mist")]
		[DataRow("Reef")]
		public void Sees_AShipOnHidingSea_OnlyFromTheNextTile(string terrain)
		{
			for (var x = 4; x <= 8; ++x)
				_board.Set(x, 5, "Sea");
			_board.Set(7, 5, terrain);
			_board.AddUnit("Cruiser", _red, 5, 5);
			var hidden = _board.AddUnit("Submarine", _blue, 7, 5);
			var open = _board.AddUnit("Submarine", _blue, 8, 5);

			var sight = RedSees();

			Assert.IsFalse(sight.Sees(hidden));
			Assert.IsTrue(sight.Sees(open), "the same ship on open sea");
		}

		[TestMethod]
		public void Sees_AnAllysUnitNextToAHiddenEnemy_RevealsIt()
		{
			_red.Team = Team.Eagles;
			_blue.Team = Team.Eagles;
			_board.Set(7, 5, "Wood");
			_board.AddUnit("Recon", _red, 5, 5);
			_board.AddUnit("Infantry", _blue, 8, 5);
			var hidden = _board.AddUnit("Infantry", _green, 7, 5);

			Assert.IsTrue(RedSees().Sees(hidden));
		}

		[TestMethod]
		public void Sees_AnEnemyOnHidingTerrain_NotWhenOnlyTheirOwnBuildingIsNext()
		{
			_board.Set(7, 5, "Wood");
			_board.AddBuilding(BuildingType.City, _red, 6, 5);
			var hidden = _board.AddUnit("Infantry", _blue, 7, 5);

			Assert.IsFalse(RedSees().Sees(hidden));
		}

		[TestMethod]
		public void Sees_AnAircraftOverAWood_FromAfar()
		{
			_board.Set(7, 5, "Wood");
			_board.AddUnit("Recon", _red, 5, 5);
			var copter = _board.AddUnit("Battle Copter", _blue, 7, 5);

			Assert.IsTrue(RedSees().Sees(copter));
		}

		[TestMethod]
		public void Sees_AnAircraftOutOfSight_NotEvenOverPlains()
		{
			_board.AddUnit("Infantry", _red, 5, 5);
			var fighter = _board.AddUnit("Fighter", _blue, 9, 5);

			Assert.IsFalse(RedSees().Sees(fighter));
		}

		[TestMethod]
		public void Sees_NotTheUnitsAboardAnEnemyCarrier()
		{
			_board.AddUnit("Recon", _red, 5, 5);
			var rig = _board.AddUnit("Rig", _blue, 6, 5);
			var aboard = _board.Catalog.Create("Infantry", _blue, rig.Position);
			aboard.Board(rig);

			var sight = RedSees();

			Assert.IsTrue(sight.Sees(rig));
			Assert.IsFalse(sight.Sees(aboard));
		}

		[TestMethod]
		public void Sees_UnitsAboardItsOwnCarrier_ButTheyDontSeeForIt()
		{
			var rig = _board.AddUnit("Rig", _red, 5, 5); // vision 1
			var aboard = _board.Catalog.Create("Infantry", _red, rig.Position); // vision 2, if it were on the map
			aboard.Board(rig);

			var sight = RedSees();

			Assert.IsTrue(sight.Sees(new Point(6, 5)), "the carrier's own vision");
			Assert.IsFalse(sight.Sees(new Point(7, 5)), "the units aboard add none");
			Assert.IsTrue(sight.Sees(aboard));
		}

		[TestMethod]
		public void VisibleUnitAt_IsTheUnitWhenSeen_OtherwiseNull()
		{
			_board.Set(6, 7, "Wood");
			_board.AddUnit("Infantry", _red, 5, 5);
			var seen = _board.AddUnit("Infantry", _blue, 6, 5);
			_board.AddUnit("Infantry", _blue, 6, 7);
			_board.AddUnit("Infantry", _blue, 10, 10);

			var sight = RedSees();

			Assert.AreSame(seen, sight.VisibleUnitAt(new Point(6, 5)));
			Assert.IsNull(sight.VisibleUnitAt(new Point(6, 7)), "hidden in a wood");
			Assert.IsNull(sight.VisibleUnitAt(new Point(10, 10)), "out of sight");
			Assert.IsNull(sight.VisibleUnitAt(new Point(1, 1)), "an empty tile");
		}
	}
}
