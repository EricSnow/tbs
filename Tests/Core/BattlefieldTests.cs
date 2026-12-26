using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	[TestClass]
	public class BattlefieldTests
	{
		private Player _red;
		private Board _board;
		private Battlefield _battlefield;

		[TestInitialize]
		public void CreateBattlefield()
		{
			_red = new Player(1, 1);
			_board = new Board(4, 3, _red);
			_battlefield = _board.Battlefield;
		}

		[TestMethod]
		public void WidthAndHeight_AreTheMaps()
		{
			Assert.AreEqual(4, _battlefield.Width);
			Assert.AreEqual(3, _battlefield.Height);
		}

		[TestMethod]
		[DataRow(0, 1, true, DisplayName = "inside the left edge")]
		[DataRow(-1, 1, false, DisplayName = "outside the left edge")]
		[DataRow(3, 1, true, DisplayName = "inside the right edge")]
		[DataRow(4, 1, false, DisplayName = "outside the right edge")]
		[DataRow(1, 0, true, DisplayName = "inside the top edge")]
		[DataRow(1, -1, false, DisplayName = "outside the top edge")]
		[DataRow(1, 2, true, DisplayName = "inside the bottom edge")]
		[DataRow(1, 3, false, DisplayName = "outside the bottom edge")]
		public void Contains_OnlyTilesOnTheMap(int x, int y, bool expected)
		{
			Assert.AreEqual(expected, _battlefield.Contains(new Point(x, y)));
		}

		[TestMethod]
		public void TerrainAt_IsTheTilesTerrain()
		{
			_board.Set(3, 1, "Wood");

			Assert.AreEqual("Wood", _battlefield.TerrainAt(new Point(3, 1)).Type);
			Assert.AreEqual("Plains", _battlefield.TerrainAt(new Point(1, 2)).Type);
		}

		[TestMethod]
		public void BuildingAt_IsNullWithoutABuilding()
		{
			var city = _board.AddBuilding(BuildingType.City, null, 3, 1);

			Assert.AreSame(city, _battlefield.BuildingAt(new Point(3, 1)));
			Assert.IsNull(_battlefield.BuildingAt(new Point(1, 2)));
		}

		[TestMethod]
		public void UnitAt_FollowsTheUnits()
		{
			var tank = _board.AddUnit("Tank", _red, 3, 1);
			Assert.AreSame(tank, _battlefield.UnitAt(new Point(3, 1)));
			Assert.IsNull(_battlefield.UnitAt(new Point(1, 2)), "an empty tile");

			tank.Move(new Point(2, 1), 0);
			Assert.IsNull(_battlefield.UnitAt(new Point(3, 1)), "it moved away");
			Assert.AreSame(tank, _battlefield.UnitAt(new Point(2, 1)));

			_board.Units.Remove(tank);
			Assert.IsNull(_battlefield.UnitAt(new Point(2, 1)), "it left the map");
		}

		[TestMethod]
		public void AllBuildings_AreInReadingOrder()
		{
			var last = _board.AddBuilding(BuildingType.City, null, 0, 2);
			var second = _board.AddBuilding(BuildingType.Factory, _red, 3, 0);
			var third = _board.AddBuilding(BuildingType.City, null, 1, 1);
			var first = _board.AddBuilding(BuildingType.Headquarter, _red, 1, 0);

			CollectionAssert.AreEqual(new[] { first, second, third, last }, _battlefield.AllBuildings.ToList());
		}

		[TestMethod]
		public void AllBuildings_IsEmptyWithoutBuildings()
		{
			Assert.IsFalse(_battlefield.AllBuildings.Any());
		}

		[TestMethod]
		public void ASessionsBattlefield_IsItsMapAndUnits()
		{
			var city = _board.AddBuilding(BuildingType.City, null, 3, 1);
			var session = _board.Session();

			Assert.AreSame(session.Units, session.Battlefield.Units);
			Assert.AreSame(city, session.Battlefield.BuildingAt(new Point(3, 1)));
			Assert.AreEqual(session.Width, session.Battlefield.Width);
			Assert.AreEqual(session.Height, session.Battlefield.Height);
		}
	}
}
