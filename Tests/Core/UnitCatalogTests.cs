using System;
using System.IO;
using System.Linq;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.IO;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	[TestClass]
	public class UnitCatalogTests
	{
		private readonly UnitCatalog _catalog = TestData.Catalog();

		[TestMethod]
		public void Load_FromFileSystem_ReadsTheUnitsDamageChartAndRanksFiles()
		{
			var fileSystem = A.Fake<IFileSystem>();
			var units = File.ReadAllBytes(TestData.UnitsFile);
			var chart = File.ReadAllBytes(TestData.DamageChartFile);
			var ranks = File.ReadAllBytes(TestData.RanksFile);
			A.CallTo(() => fileSystem.OpenRead("units.json")).ReturnsLazily(() => new MemoryStream(units));
			A.CallTo(() => fileSystem.OpenRead("chart.json")).ReturnsLazily(() => new MemoryStream(chart));
			A.CallTo(() => fileSystem.OpenRead("ranks.json")).ReturnsLazily(() => new MemoryStream(ranks));

			var catalog = UnitCatalog.Load(fileSystem, "units.json", "chart.json", "ranks.json");

			A.CallTo(() => fileSystem.OpenRead("units.json")).MustHaveHappenedOnceExactly();
			A.CallTo(() => fileSystem.OpenRead("chart.json")).MustHaveHappenedOnceExactly();
			A.CallTo(() => fileSystem.OpenRead("ranks.json")).MustHaveHappenedOnceExactly();
			Assert.AreEqual(1500, catalog.Price("Infantry"));
			Assert.AreEqual(75, catalog.BaseDamage("Tank", "Infantry"));
			Assert.AreEqual(3, catalog.Ranks.Highest);
		}

		[TestMethod]
		public void Parse_AMistakeInAnyFile_Throws()
		{
			var units = File.ReadAllText(TestData.UnitsFile);
			var chart = File.ReadAllText(TestData.DamageChartFile);
			var ranks = File.ReadAllText(TestData.RanksFile);

			StringAssert.StartsWith(Assert.ThrowsExactly<InvalidDataException>(() => UnitCatalog.Parse("[]", chart, ranks)).Message, "Units.json");
			StringAssert.StartsWith(Assert.ThrowsExactly<InvalidDataException>(() => UnitCatalog.Parse(units, "[]", ranks)).Message, "DamageChart.json");
			StringAssert.StartsWith(Assert.ThrowsExactly<InvalidDataException>(() => UnitCatalog.Parse(units, chart, "[]")).Message, "Ranks.json");
		}

		[TestMethod]
		public void AllowingOnly_KeepsTheRanks()
		{
			Assert.AreSame(_catalog.Ranks, _catalog.AllowingOnly(new[] { "Infantry" }).Ranks);
		}

		[TestMethod]
		public void Catalogues_AreIndependent()
		{
			var custom = TestData.CatalogWithPrice("Infantry", 999);

			Assert.AreEqual(999, custom.Price("Infantry"));
			Assert.AreEqual(1500, _catalog.Price("Infantry"));
		}

		[TestMethod]
		public void IsKnown_KnownUnknownAndNullTypes()
		{
			Assert.IsTrue(_catalog.IsKnown("Infantry"));
			Assert.IsFalse(_catalog.IsKnown("Dragon"));
			Assert.IsFalse(_catalog.IsKnown(null));
			CollectionAssert.AreEquivalent(TestData.UnitTypes().ToList(), _catalog.Types.ToList());
		}

		[TestMethod]
		public void BaseDamage_IsTheBestWeaponOrZero()
		{
			Assert.AreEqual(75, _catalog.BaseDamage("Tank", "Infantry"), "machine gun");
			Assert.AreEqual(85, _catalog.BaseDamage("Tank", "Recon"), "cannon beats machine gun");
			Assert.AreEqual(0, _catalog.BaseDamage("Tank", "Fighter"), "can't hit aircraft");
			Assert.AreEqual(0, _catalog.BaseDamage("Tank", "Dragon"), "unknown type");
		}

		[TestMethod]
		public void Create_UnitKeepsItsCatalogue()
		{
			var other = TestData.Catalog();
			var player = new Player(1, 1);

			Assert.AreSame(_catalog, _catalog.Create("Tank", player, Point.Zero).Catalog);
			Assert.AreSame(other, other.Create("Tank", player, Point.Zero).Catalog);
		}

		[TestMethod]
		public void Unit_SharesItsTypesDefinition()
		{
			var player = new Player(1, 1);

			Assert.AreSame(
				_catalog.Create("Tank", player, Point.Zero).Definition,
				_catalog.Create("Tank", player, new Point(1, 1)).Definition);
		}

		[TestMethod]
		public void EveryUnitInUnitsJson_CanBeCreated()
		{
			var player = new Player(1, 1);
			foreach (var type in TestData.UnitTypes())
			{
				var unit = _catalog.Create(type, player, new Point(2, 3));
				Assert.IsNotNull(unit, type);
				Assert.AreEqual(type, unit.Type);
				Assert.AreEqual(new Point(2, 3), unit.Position);
				Assert.AreEqual(100, unit.Life);
				Assert.AreSame(player, unit.Player);
			}
			Assert.AreEqual(TestData.UnitTypes().Count, player.Units.Count);
		}

		[TestMethod]
		public void Unit_ReadsStatsFromUnitsJson()
		{
			var mech = _catalog.Create("Mech", new Player(1, 1), Point.Zero);

			Assert.AreEqual(2, mech.MovingDistance);
			Assert.AreEqual(2, mech.VisionDistance);
			Assert.IsTrue(mech.CanCapture);
			Assert.AreEqual(2500, mech.Price);
			Assert.AreEqual(3, mech.Ammo);
			Assert.AreEqual(1, mech.RangeMin);
			Assert.AreEqual(1, mech.RangeMax);
			Assert.AreEqual(70, mech.Gas);
			Assert.AreEqual(MoveType.Bazooka, mech.MovementType);
			Assert.AreEqual(UnitType.Infantry, mech.UType);
			Assert.AreEqual(Weapon.Bazooka, mech.MainWeapon);
			Assert.AreEqual(Weapon.MachineGun, mech.SecondaryWeapon);
			Assert.AreEqual(BuildingType.Factory, mech.Building);
			Assert.IsFalse(mech.Moved);
		}

		[TestMethod]
		public void Unit_WithoutWeapons_HasNoneForBoth()
		{
			var copter = _catalog.Create("Transport Copter", new Player(1, 1), Point.Zero);

			Assert.AreEqual(Weapon.None, copter.MainWeapon);
			Assert.AreEqual(Weapon.None, copter.SecondaryWeapon);
		}

		[TestMethod]
		[DataRow("Infantry")]
		[DataRow("Mech")]
		[DataRow("Bike")]
		[DataRow("Recon")]
		public void UnitsThatCapture(string type)
		{
			Assert.IsTrue(_catalog.Definition(type).CanCapture);
		}

		[TestMethod]
		public void OnlyFootSoldiersBikesAndRecons_Capture()
		{
			CollectionAssert.AreEquivalent(
				new[] { "Infantry", "Mech", "Bike", "Recon" },
				_catalog.Types.Where(t => _catalog.Definition(t).CanCapture).ToArray());
		}

		[TestMethod]
		public void Rig_HasAMachineGunLikeInfantry()
		{
			var player = new Player(1, 1);
			var rig = _catalog.Create("Rig", player, Point.Zero);

			Assert.AreEqual(Weapon.MachineGun, rig.SecondaryWeapon);
			Assert.AreEqual(1, rig.RangeMin);
			Assert.AreEqual(1, rig.RangeMax);
			foreach (var defender in TestData.UnitTypes())
			{
				var target = _catalog.Create(defender, player, Point.Zero);
				Assert.AreEqual(
					_catalog.Damage(_catalog.Create("Infantry", player, Point.Zero), target),
					_catalog.Damage(rig, target),
					defender);
			}
		}

		[TestMethod]
		[DataRow("Recon", 2, 1, "Infantry,Mech")]
		[DataRow("Rig", 1, 4, "Infantry,Mech")]
		[DataRow("Transport Copter", 4, 4, "Infantry,Mech,Bike,Recon,Flare,Anti-Air,Tank,Medium Tank,Artillery,Anti-Tank")]
		[DataRow("Gunboat", 999, 2, "Infantry,Mech")]
		[DataRow("Cruiser", 999, 0, "")]
		[DataRow("Submarine", 999, 4, "Cruise Missile")]
		[DataRow("Carrier", 999, 8, "Fighter,Bomber,Seaplane,Duster,Battle Copter,Transport Copter")]
		[DataRow("Lander", 999, 4, "Infantry,Mech,Bike,Recon,Flare,Anti-Air,Tank,Medium Tank,War Tank,Artillery,Anti-Tank")]
		[DataRow("Infantry", 1, 0, "")]
		[DataRow("War Tank", 4, 0, "")]
		[DataRow("Bomber", 6, 0, "")]
		[DataRow("Missile Truck", 1, 0, "")]
		[DataRow("Battleship", 999, 0, "")]
		public void UnitsJson_CarryValues(string type, int size, int capacity, string canCarry)
		{
			var definition = _catalog.Create(type, new Player(1, 1), Point.Zero).Definition;

			Assert.AreEqual(size, definition.CarrySize);
			Assert.AreEqual(capacity, definition.CarryCapacity);
			Assert.AreEqual(canCarry, string.Join(",", definition.CanCarry));
		}

		[TestMethod]
		public void Unit_UnknownType_ReturnsNull()
		{
			var player = new Player(1, 1);

			Assert.IsNull(_catalog.Create("Dragon", player, Point.Zero));
			Assert.AreEqual(0, player.Units.Count);
		}

		[TestMethod]
		public void Unit_WhenPaying_DeductsThePrice()
		{
			var player = new Player(1, 1, 2000);

			var unit = _catalog.Create("Infantry", player, Point.Zero, true);

			Assert.IsNotNull(unit);
			Assert.AreEqual(500, player.Money);
		}

		[TestMethod]
		public void Unit_WhenPayingWithoutEnoughMoney_ReturnsNullAndKeepsTheMoney()
		{
			var player = new Player(1, 1, 1000);

			Assert.IsNull(_catalog.Create("Infantry", player, Point.Zero, true));
			Assert.AreEqual(1000, player.Money);
			Assert.AreEqual(0, player.Units.Count);
		}

		[TestMethod]
		public void Price_KnownAndUnknownTypes()
		{
			Assert.AreEqual(7000, _catalog.Price("Tank"));
			Assert.AreEqual(28000, _catalog.Price("Carrier"));
			Assert.AreEqual(-1, _catalog.Price("Dragon"));
		}

		[TestMethod]
		[DataRow(BuildingType.Factory, 15, 1500)]
		[DataRow(BuildingType.Port, 6, 6000)]
		[DataRow(BuildingType.Airport, 5, 5000)]
		[DataRow(BuildingType.City, 0, 0)]
		[DataRow(BuildingType.Headquarter, 0, 0)]
		public void GetPrices_ListsTheUnitsABuildingProduces(BuildingType building, int count, int cheapest)
		{
			var prices = _catalog.GetPrices(building);

			Assert.AreEqual(count, prices.Count);
			if (count > 0)
				Assert.AreEqual(cheapest, prices.Values.Min());
		}

		[TestMethod]
		[DataRow("Infantry", "Infantry", 0, 55)]
		[DataRow("Tank", "Tank", 55, 8)]
		[DataRow("Artillery", "Infantry", 90, 0)]
		[DataRow("Infantry", "Fighter", -1, -1)]
		public void Damage_ReadsTheDamageChart(string attacker, string defender, int main, int secondary)
		{
			var player = new Player(1, 1);
			var damage = _catalog.Damage(
				_catalog.Create(attacker, player, Point.Zero),
				_catalog.Create(defender, player, Point.Zero));

			Assert.AreEqual(main, damage.Main);
			Assert.AreEqual(secondary, damage.Secondary);
		}
	}
}
