using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	[TestClass]
	public class BuildingTests
	{
		private Player _red;
		private Player _blue;
		private readonly UnitCatalog _catalog = TestData.Catalog();

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
		}

		[TestMethod]
		public void Constructor_RegistersTheBuildingWithItsOwner()
		{
			var city = new Building(BuildingType.City, _red, new Vector2(3, 4));

			Assert.AreEqual(BuildingType.City, city.Type);
			Assert.AreEqual(new Vector2(3, 4), city.Position);
			Assert.AreSame(_red, city.Player);
			CollectionAssert.Contains(_red.Buildings, city);
			Assert.IsNull(_red.Headquarter);
			Assert.IsFalse(city.Neutralized);
			Assert.IsNull(city.HomePlayer);
		}

		[TestMethod]
		public void Constructor_SetsThePlayersHeadquarters()
		{
			var hq = new Building(BuildingType.Headquarter, _red, Vector2.Zero);

			Assert.AreSame(hq, _red.Headquarter);
			Assert.AreSame(_red, hq.HomePlayer);
		}

		[TestMethod]
		public void Constructor_Neutral()
		{
			var city = new Building(BuildingType.City, null, Vector2.Zero);

			Assert.IsNull(city.Player);
		}

		[TestMethod]
		public void ChangingOwner_MovesTheBuildingBetweenPlayers()
		{
			var city = new Building(BuildingType.City, _red, Vector2.Zero);

			city.Player = _blue;

			CollectionAssert.DoesNotContain(_red.Buildings, city);
			CollectionAssert.Contains(_blue.Buildings, city);
			Assert.IsFalse(_red.Defeated);
		}

		[TestMethod]
		public void ChangingOwner_ToTheSameOwner_DoesNothing()
		{
			var city = new Building(BuildingType.City, _red, Vector2.Zero);

			city.Player = _red;

			Assert.AreEqual(1, _red.Buildings.Count);
		}

		[TestMethod]
		public void ChangingTheHeadquartersOwner_KeepsItsHomePlayer()
		{
			// Only capturing decides defeat (#77); setting the owner (maps, defeat) doesn't.
			var hq = new Building(BuildingType.Headquarter, _red, Vector2.Zero);

			hq.Player = null;

			Assert.IsFalse(_red.Defeated);
			Assert.AreSame(hq, _red.Headquarter);
			Assert.AreSame(_red, hq.HomePlayer);
		}

		[TestMethod]
		public void Capture_AnEnemyBuilding_MakesItNeutralAndMarksIt()
		{
			var city = new Building(BuildingType.City, _blue, Vector2.Zero);

			city.Capture(_catalog.Create("Infantry", _red, Vector2.Zero));

			Assert.IsNull(city.Player);
			CollectionAssert.DoesNotContain(_blue.Buildings, city);
			Assert.IsTrue(city.Neutralized);
		}

		[TestMethod]
		public void Capture_ANeutralBuilding_TakesItAtOnce()
		{
			var city = new Building(BuildingType.City, null, Vector2.Zero);

			city.Capture(_catalog.Create("Infantry", _red, Vector2.Zero));

			Assert.AreSame(_red, city.Player);
			CollectionAssert.Contains(_red.Buildings, city);
			Assert.IsFalse(city.Neutralized);
		}

		[TestMethod]
		public void Capture_TwiceFromAnEnemy_NeutralThenOurs()
		{
			var city = new Building(BuildingType.City, _blue, Vector2.Zero);
			var infantry = _catalog.Create("Infantry", _red, Vector2.Zero);

			city.Capture(infantry);
			city.Capture(infantry);

			Assert.AreSame(_red, city.Player);
			Assert.IsFalse(city.Neutralized);
		}

		[TestMethod]
		public void Capture_LifeDoesntMatter()
		{
			var city = new Building(BuildingType.City, null, Vector2.Zero);
			var infantry = _catalog.Create("Infantry", _red, Vector2.Zero);
			infantry.Life = 1;

			city.Capture(infantry);

			Assert.AreSame(_red, city.Player);
		}

		[TestMethod]
		public void Capture_OurOwnBuilding_DoesNothing()
		{
			var city = new Building(BuildingType.City, _red, Vector2.Zero);

			city.Capture(_catalog.Create("Infantry", _red, Vector2.Zero));

			Assert.AreSame(_red, city.Player);
			Assert.IsFalse(city.Neutralized);
		}

		[TestMethod]
		public void Capture_AnEnemyHeadquarters_MakesItNeutral_WithoutDefeatingItsOwner()
		{
			var hq = new Building(BuildingType.Headquarter, _blue, Vector2.Zero);

			hq.Capture(_catalog.Create("Infantry", _red, Vector2.Zero));

			Assert.IsNull(hq.Player);
			Assert.IsFalse(_blue.Defeated);
			Assert.AreSame(hq, _blue.Headquarter);
		}

		[TestMethod]
		public void Capture_ANeutralEnemyHeadquarters_DefeatsItsOwner()
		{
			var hq = new Building(BuildingType.Headquarter, _blue, Vector2.Zero);
			var infantry = _catalog.Create("Infantry", _red, Vector2.Zero);

			hq.Capture(infantry);
			hq.Capture(infantry);

			Assert.AreSame(_red, hq.Player);
			Assert.IsTrue(_blue.Defeated);
			Assert.AreEqual("Player 1 captured Player 2's HQ.", _blue.DefeatReason);
		}

		[TestMethod]
		public void Capture_OurOwnNeutralHeadquarters_WinsItBack()
		{
			var hq = new Building(BuildingType.Headquarter, _blue, Vector2.Zero);
			hq.Capture(_catalog.Create("Infantry", _red, Vector2.Zero));

			hq.Capture(_catalog.Create("Infantry", _blue, Vector2.One));

			Assert.AreSame(_blue, hq.Player);
			Assert.IsFalse(_blue.Defeated);
			Assert.IsFalse(hq.Neutralized);
		}

		[TestMethod]
		public void Capture_AHeadquartersNobodyStartedWith_IsAnOrdinaryBuilding()
		{
			var hq = new Building(BuildingType.Headquarter, null, Vector2.Zero);

			hq.Capture(_catalog.Create("Infantry", _red, Vector2.Zero));

			Assert.AreSame(_red, hq.Player);
			Assert.IsFalse(_red.Defeated);
			Assert.IsNull(_red.Headquarter);
		}

		[TestMethod]
		public void ClearNeutralMark_OnlyTheCapturerClearsIt()
		{
			var city = new Building(BuildingType.City, _blue, Vector2.Zero);
			city.Capture(_catalog.Create("Infantry", _red, Vector2.Zero));

			city.ClearNeutralMark(_blue);
			Assert.IsTrue(city.Neutralized, "still marked during the other players' turns");

			city.ClearNeutralMark(_red);
			Assert.IsFalse(city.Neutralized);
			Assert.IsNull(city.Player, "still neutral");
		}
	}
}
