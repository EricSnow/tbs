using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.IO;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	[TestClass]
	public class UnitCreatorTests
	{
		[TestCleanup]
		public void RestoreUnits()
		{
			UnitCreator.Initialize(TestData.UnitsXml());
		}

		[TestMethod]
		public void Initialize_FromFileSystem_ReadsTheUnitsFile()
		{
			var fileSystem = A.Fake<IFileSystem>();
			var xml = File.ReadAllBytes(TestData.UnitsFile);
			A.CallTo(() => fileSystem.OpenRead("units.xml")).ReturnsLazily(() => new MemoryStream(xml));

			UnitCreator.Initialize(fileSystem, "units.xml");

			A.CallTo(() => fileSystem.OpenRead("units.xml")).MustHaveHappenedOnceExactly();
			Assert.AreEqual(1500, UnitCreator.Price("Infantry"));
		}

		[TestMethod]
		public void Initialize_FromAFileWithADtd_RefusesItAndKeepsTheCurrentUnits()
		{
			var fileSystem = A.Fake<IFileSystem>();
			var xml = Encoding.UTF8.GetBytes(
				"<?xml version=\"1.0\"?>\n<!DOCTYPE Units [<!ENTITY price \"1\">]>\n" +
				"<Units><Unit Name=\"Infantry\" Price=\"&price;\" /></Units>");
			A.CallTo(() => fileSystem.OpenRead("units.xml")).ReturnsLazily(() => new MemoryStream(xml));

			Assert.ThrowsExactly<XmlException>(() => UnitCreator.Initialize(fileSystem, "units.xml"));
			Assert.AreEqual(1500, UnitCreator.Price("Infantry"));
		}

		[TestMethod]
		public void Initialize_WithoutUnitsRoot_Throws()
		{
			Assert.ThrowsExactly<Exception>(() => UnitCreator.Initialize(XDocument.Parse("<Things />")));
		}

		[TestMethod]
		public void Initialize_WithAnInvalidUnit_ThrowsAndKeepsTheCurrentUnits()
		{
			var units = TestData.UnitsXml();
			units.Root.Element("Unit").SetAttributeValue("Price", "free");

			Assert.ThrowsExactly<InvalidDataException>(() => UnitCreator.Initialize(units));
			Assert.AreEqual(1500, UnitCreator.Price("Infantry"));
		}

		[TestMethod]
		public void Unit_SharesItsTypesDefinition()
		{
			var player = new Player(1, 1);

			Assert.AreSame(
				UnitCreator.Unit("Tank", player, Vector2.Zero).Definition,
				UnitCreator.Unit("Tank", player, Vector2.One).Definition);
		}

		[TestMethod]
		public void EveryUnitInUnitsXml_CanBeCreated()
		{
			var player = new Player(1, 1);
			foreach (var type in TestData.UnitTypes())
			{
				var unit = UnitCreator.Unit(type, player, new Vector2(2, 3));
				Assert.IsNotNull(unit, type);
				Assert.AreEqual(type, unit.Type);
				Assert.AreEqual(new Vector2(2, 3), unit.Position);
				Assert.AreEqual(100, unit.Life);
				Assert.AreSame(player, unit.Player);
			}
			Assert.AreEqual(TestData.UnitTypes().Count, player.Units.Count);
		}

		[TestMethod]
		public void Unit_ReadsStatsFromUnitsXml()
		{
			var mech = UnitCreator.Unit("Mech", new Player(1, 1), Vector2.Zero);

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
			Assert.AreEqual("Factory", mech.Building);
			Assert.IsFalse(mech.Moved);
		}

		[TestMethod]
		public void Unit_WithoutWeapons_HasNoneForBoth()
		{
			var copter = UnitCreator.Unit("Transport Copter", new Player(1, 1), Vector2.Zero);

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
			Assert.IsTrue(UnitCreator.Definition(type).CanCapture);
		}

		[TestMethod]
		public void OnlyFootSoldiersBikesAndRecons_Capture()
		{
			CollectionAssert.AreEquivalent(
				new[] { "Infantry", "Mech", "Bike", "Recon" },
				UnitCreator.Types.Where(t => UnitCreator.Definition(t).CanCapture).ToArray());
		}

		[TestMethod]
		public void Rig_HasAMachineGunLikeInfantry()
		{
			var player = new Player(1, 1);
			var rig = UnitCreator.Unit("Rig", player, Vector2.Zero);

			Assert.AreEqual(Weapon.MachineGun, rig.SecondaryWeapon);
			Assert.AreEqual(1, rig.RangeMin);
			Assert.AreEqual(1, rig.RangeMax);
			foreach (var defender in TestData.UnitTypes())
			{
				var target = UnitCreator.Unit(defender, player, Vector2.Zero);
				Assert.AreEqual(
					UnitCreator.Damage(UnitCreator.Unit("Infantry", player, Vector2.Zero), target),
					UnitCreator.Damage(rig, target),
					defender);
			}
		}

		[TestMethod]
		public void Initialize_WithAnUnknownCargoType_Throws()
		{
			var units = TestData.UnitsXml();
			units.Root.Elements().Single(e => e.Attribute("Name").Value == "Rig").SetAttributeValue("CanCarry", "Infantry,Dragon");

			var error = Assert.ThrowsExactly<InvalidDataException>(() => UnitCreator.Initialize(units));
			StringAssert.Contains(error.Message, "Dragon");
			Assert.AreEqual(2, UnitCreator.Unit("Rig", new Player(1, 1), Vector2.Zero).Definition.CanCarry.Count);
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
		public void UnitsXml_CarryValues(string type, int size, int capacity, string canCarry)
		{
			var definition = UnitCreator.Unit(type, new Player(1, 1), Vector2.Zero).Definition;

			Assert.AreEqual(size, definition.CarrySize);
			Assert.AreEqual(capacity, definition.CarryCapacity);
			Assert.AreEqual(canCarry, string.Join(",", definition.CanCarry));
		}

		[TestMethod]
		public void Unit_UnknownType_ReturnsNull()
		{
			var player = new Player(1, 1);

			Assert.IsNull(UnitCreator.Unit("Dragon", player, Vector2.Zero));
			Assert.AreEqual(0, player.Units.Count);
		}

		[TestMethod]
		public void Unit_WhenPaying_DeductsThePrice()
		{
			var player = new Player(1, 1, 2000);

			var unit = UnitCreator.Unit("Infantry", player, Vector2.Zero, true);

			Assert.IsNotNull(unit);
			Assert.AreEqual(500, player.Money);
		}

		[TestMethod]
		public void Unit_WhenPayingWithoutEnoughMoney_ReturnsNullAndKeepsTheMoney()
		{
			var player = new Player(1, 1, 1000);

			Assert.IsNull(UnitCreator.Unit("Infantry", player, Vector2.Zero, true));
			Assert.AreEqual(1000, player.Money);
			Assert.AreEqual(0, player.Units.Count);
		}

		[TestMethod]
		public void Price_KnownAndUnknownTypes()
		{
			Assert.AreEqual(7000, UnitCreator.Price("Tank"));
			Assert.AreEqual(28000, UnitCreator.Price("Carrier"));
			Assert.AreEqual(-1, UnitCreator.Price("Dragon"));
		}

		[TestMethod]
		[DataRow("Factory", 15, 1500)]
		[DataRow("Port", 6, 6000)]
		[DataRow("Airport", 5, 5000)]
		[DataRow("City", 0, 0)]
		[DataRow("Headquarter", 0, 0)]
		public void GetPrices_ListsTheUnitsABuildingProduces(string building, int count, int cheapest)
		{
			var prices = UnitCreator.GetPrices(building);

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
			var damage = UnitCreator.Damage(
				UnitCreator.Unit(attacker, player, Vector2.Zero),
				UnitCreator.Unit(defender, player, Vector2.Zero));

			Assert.AreEqual(main, damage.Item1);
			Assert.AreEqual(secondary, damage.Item2);
		}
	}
}
