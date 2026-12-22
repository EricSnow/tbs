using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// The bundled map "1W2 - Four Corners" keeps what it was designed for (#126): four equal
	/// starts on an island, with a city in the middle that ships can come close to.
	/// </summary>
	[TestClass]
	public class FourCornersMapTests
	{
		private const string MapName = "1W2 - Four Corners";

		/// <summary>More than any trip across the map costs.</summary>
		private const int Unlimited = 1000;

		private Terrain[] _terrainTypes;
		private Map _map;

		[TestInitialize]
		public void LoadMap()
		{
			_terrainTypes = GameData.CreateTerrains();
			_map = Map.Parse(MapName, File.ReadLines(Path.Combine(TestData.MapsDirectory, MapName + ".txt")),
				_terrainTypes, TestData.Catalog(), (index, version) => new Player(index + 1, version));
		}

		private IEnumerable<Point> Tiles =>
			from y in Enumerable.Range(0, _map.Height)
			from x in Enumerable.Range(0, _map.Width)
			select new Point(x, y);

		private IEnumerable<Building> Neutral(BuildingType type) =>
			_map.Buildings.Cast<Building>().Where(b => b != null && b.Player == null && b.Type == type);

		/// <summary>The cities on the island in the middle, inside the ring of water.</summary>
		private IEnumerable<Building> CentreCities =>
			Neutral(BuildingType.City).Where(b => new Rectangle(12, 8, 6, 4).Contains(b.Position));

		private static Point FactoryOf(Player player) => player.Buildings.Single(b => b.Type == BuildingType.Factory).Position;

		/// <summary>The map with no units in the way.</summary>
		private Battlefield EmptyMap => new Battlefield(_map.Terrains, _map.Buildings, new List<Unit>());

		private MovementRange Reach(string unitType, Player player, Point from, int maxCost) =>
			new MovementRange(EmptyMap, _map.Catalog.Create(unitType, player, from), maxCost);

		/// <summary>What a new Infantry can reach from its player's factory in a number of turns on open ground.</summary>
		private MovementRange InfantryReach(Player player, int turns)
		{
			var infantry = _map.Catalog.Create("Infantry", player, FactoryOf(player));
			return new MovementRange(EmptyMap, infantry, turns * infantry.MovingDistance);
		}

		[TestMethod]
		public void TheMapChecks_FindNoProblems()
		{
			var problems = MapChecks.Check(MapDocument.FromMap(_map, _terrainTypes), _terrainTypes);

			Assert.AreEqual(0, problems.Count, string.Join("\n", problems.Select(p => p.Message)));
		}

		[TestMethod]
		public void ItIsAnIsland_AsLargeAsMapsCanBe()
		{
			Assert.AreEqual(MapDocument.MaxWidth, _map.Width);
			Assert.AreEqual(MapDocument.MaxHeight, _map.Height);
			foreach (var tile in Tiles.Where(t => t.X == 0 || t.Y == 0 || t.X == _map.Width - 1 || t.Y == _map.Height - 1))
				Assert.IsTrue(_map.Terrains[tile.Y, tile.X].IsSea(), tile.ToString());
		}

		[TestMethod]
		public void EachOfTheFourPlayers_StartsWithAHeadquartersACityAndAFactory()
		{
			Assert.AreEqual(MapDocument.MaxPlayers, _map.Players.Length);
			foreach (var player in _map.Players)
				CollectionAssert.AreEquivalent(
					new[] { BuildingType.Headquarter, BuildingType.City, BuildingType.Factory },
					player.Buildings.Select(b => b.Type).ToArray(),
					$"player {player.Number}");
			Assert.AreEqual(0, _map.Units.Count);
		}

		/// <summary>The corners mirror each other, so no player starts better off.</summary>
		[TestMethod]
		public void TheFourCorners_AreTheSame()
		{
			foreach (var tile in Tiles)
				foreach (var mirrored in new[] { new Point(_map.Width - 1 - tile.X, tile.Y), new Point(tile.X, _map.Height - 1 - tile.Y) })
				{
					Assert.AreSame(_map.Terrains[tile.Y, tile.X], _map.Terrains[mirrored.Y, mirrored.X], $"terrain at {tile} and {mirrored}");
					var building = _map.Buildings[tile.Y, tile.X];
					var other = _map.Buildings[mirrored.Y, mirrored.X];
					Assert.AreEqual(building?.Type, other?.Type, $"building at {tile} and {mirrored}");
					Assert.AreEqual(building?.Player == null, other?.Player == null, $"owner at {tile} and {mirrored}");
				}
		}

		[TestMethod]
		public void EachPlayer_HasANeutralCityOneTurnAway()
		{
			foreach (var player in _map.Players)
			{
				var reach = InfantryReach(player, 1);
				Assert.AreEqual(1, Neutral(BuildingType.City).Count(b => reach.CanReach(b.Position)), $"player {player.Number}");
			}
		}

		[TestMethod]
		public void EachPlayer_HasAnExpansionAreaAndAPortTwoTurnsAway()
		{
			foreach (var player in _map.Players)
			{
				var oneTurn = InfantryReach(player, 1);
				var twoTurns = InfantryReach(player, 2);
				foreach (var type in new[] { BuildingType.Factory, BuildingType.Airport, BuildingType.City, BuildingType.Port })
					Assert.AreEqual(1, Neutral(type).Count(b => twoTurns.CanReach(b.Position) && !oneTurn.CanReach(b.Position)),
						$"player {player.Number}, {type}");
			}
		}

		[TestMethod]
		public void ShipsFromEveryPort_ReachTheOceanAndTheCentre()
		{
			Assert.AreEqual(4, Neutral(BuildingType.Port).Count());
			foreach (var port in Neutral(BuildingType.Port))
			{
				var reach = Reach("Cruiser", _map.Players[0], port.Position, Unlimited);

				Assert.IsTrue(reach.CanReach(Point.Zero), $"ocean from {port.Position}");
				foreach (var corner in new[] { new Point(11, 7), new Point(18, 7), new Point(11, 12), new Point(18, 12) })
					Assert.IsTrue(reach.CanReach(corner), $"{corner}, round the centre, from {port.Position}");
			}
		}

		[TestMethod]
		public void Vehicles_ReachTheCentreAndTheOtherPlayers()
		{
			Assert.AreEqual(8, CentreCities.Count());
			foreach (var player in _map.Players)
			{
				var reach = Reach("Tank", player, FactoryOf(player), Unlimited);

				foreach (var building in CentreCities.Concat(_map.Players.Select(p => p.Headquarter)))
					Assert.IsTrue(reach.CanReach(building.Position), $"player {player.Number} to {building.Position}");
			}
		}

		[TestMethod]
		public void WithoutTheBridges_VehiclesStayInTheirCorner()
		{
			foreach (var tile in Tiles)
			{
				var type = _map.Terrains[tile.Y, tile.X].Type;
				if (type == "BridgeSea" || type == "BridgeRiver")
					_map.Terrains[tile.Y, tile.X] = _terrainTypes.Single(t => t.Type == type.Substring("Bridge".Length));
			}

			foreach (var player in _map.Players)
			{
				var reach = Reach("Tank", player, FactoryOf(player), Unlimited);

				foreach (var building in CentreCities.Concat(_map.Players.Where(p => p != player).Select(p => p.Headquarter)))
					Assert.IsFalse(reach.CanReach(building.Position), $"player {player.Number} to {building.Position}");
			}
		}
	}
}
