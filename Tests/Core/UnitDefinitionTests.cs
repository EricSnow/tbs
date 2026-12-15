using System.IO;
using System.Linq;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	[TestClass]
	public class UnitDefinitionTests
	{
		private static XElement Mech() => XElement.Parse(
			"<Unit Name=\"Mech\" Price=\"2500\" Gas=\"70\" MovementType=\"Bazooka\" MovementDistance=\"2\" " +
			"UnitType=\"Infantry\" Vision=\"2\" MainWeapon=\"Bazooka\" SecondaryWeapon=\"MachineGun\" Ammo=\"3\" " +
			"AttackRangeMin=\"1\" AttackRangeMax=\"1\" CanCapture=\"True\" Building=\"Factory\" />");

		[TestMethod]
		public void FromXml_ReadsEveryAttribute()
		{
			var mech = UnitDefinition.FromXml(Mech());

			Assert.AreEqual("Mech", mech.Name);
			Assert.AreEqual(2500, mech.Price);
			Assert.AreEqual(70, mech.Gas);
			Assert.AreEqual(MoveType.Bazooka, mech.MovementType);
			Assert.AreEqual(2, mech.MovementDistance);
			Assert.AreEqual(UnitType.Infantry, mech.UnitType);
			Assert.AreEqual(2, mech.Vision);
			Assert.AreEqual(Weapon.Bazooka, mech.MainWeapon);
			Assert.AreEqual(Weapon.MachineGun, mech.SecondaryWeapon);
			Assert.AreEqual(3, mech.Ammo);
			Assert.AreEqual(1, mech.AttackRangeMin);
			Assert.AreEqual(1, mech.AttackRangeMax);
			Assert.IsTrue(mech.CanCapture);
			Assert.AreEqual(BuildingType.Factory, mech.Building);
		}

		[TestMethod]
		public void FromXml_MadeByAUnit_HasNoBuilding()
		{
			var element = Mech();
			element.SetAttributeValue("Building", "!Carrier");

			Assert.IsNull(UnitDefinition.FromXml(element).Building);
		}

		[TestMethod]
		public void FromXml_WithoutCarryAttributes_TakesUpOneAndCarriesNothing()
		{
			var mech = UnitDefinition.FromXml(Mech());

			Assert.AreEqual(1, mech.CarrySize);
			Assert.AreEqual(0, mech.CarryCapacity);
			Assert.AreEqual(0, mech.CanCarry.Count);
			Assert.IsFalse(mech.CanCarryType("Infantry"));
		}

		[TestMethod]
		public void FromXml_ReadsTheCarryAttributes()
		{
			var element = Mech();
			element.SetAttributeValue("CarrySize", "2");
			element.SetAttributeValue("CarryCapacity", "3");
			element.SetAttributeValue("CanCarry", "Infantry, Bike ,,");

			var mech = UnitDefinition.FromXml(element);

			Assert.AreEqual(2, mech.CarrySize);
			Assert.AreEqual(3, mech.CarryCapacity);
			CollectionAssert.AreEqual(new[] { "Infantry", "Bike" }, mech.CanCarry.ToArray());
			Assert.IsTrue(mech.CanCarryType("Bike"));
			Assert.IsFalse(mech.CanCarryType("Tank"));
		}

		[TestMethod]
		[DataRow("CarryCapacity", "2")]
		[DataRow("CanCarry", "Infantry")]
		public void FromXml_CarryCapacityAndCanCarryGoTogether(string attribute, string value)
		{
			var element = Mech();
			element.SetAttributeValue(attribute, value);

			var error = Assert.ThrowsExactly<InvalidDataException>(() => UnitDefinition.FromXml(element));
			StringAssert.Contains(error.Message, "Mech");
		}

		[TestMethod]
		[DataRow("CarrySize", "0")]
		[DataRow("CarryCapacity", "-1")]
		[DataRow("CarrySize", "big")]
		public void FromXml_InvalidCarryValue_Throws(string attribute, string value)
		{
			var element = Mech();
			element.SetAttributeValue(attribute, value);

			var error = Assert.ThrowsExactly<InvalidDataException>(() => UnitDefinition.FromXml(element));
			StringAssert.Contains(error.Message, attribute);
		}

		[TestMethod]
		public void FromXml_WithoutTheOneShotFlags_IsAnOrdinaryUnit()
		{
			var mech = UnitDefinition.FromXml(Mech());

			Assert.IsFalse(mech.DestroyedAfterAttacking);
			Assert.IsFalse(mech.DestroyedWhenAttacked);
		}

		[TestMethod]
		public void FromXml_ReadsTheOneShotFlags()
		{
			var element = Mech();
			element.SetAttributeValue("DestroyedAfterAttacking", "True");
			element.SetAttributeValue("DestroyedWhenAttacked", "true");

			var mech = UnitDefinition.FromXml(element);

			Assert.IsTrue(mech.DestroyedAfterAttacking);
			Assert.IsTrue(mech.DestroyedWhenAttacked);
		}

		[TestMethod]
		[DataRow("DestroyedAfterAttacking")]
		[DataRow("DestroyedWhenAttacked")]
		public void FromXml_InvalidOneShotFlag_Throws(string attribute)
		{
			var element = Mech();
			element.SetAttributeValue(attribute, "sometimes");

			var error = Assert.ThrowsExactly<InvalidDataException>(() => UnitDefinition.FromXml(element));
			StringAssert.Contains(error.Message, attribute);
		}

		[TestMethod]
		public void FromXml_EmptyWeapon_IsNone()
		{
			var element = Mech();
			element.SetAttributeValue("MainWeapon", "");
			element.SetAttributeValue("Ammo", "-1");

			Assert.AreEqual(Weapon.None, UnitDefinition.FromXml(element).MainWeapon);
		}

		[TestMethod]
		[DataRow("0")]
		[DataRow("3")]
		public void FromXml_AmmoWithoutAMainWeapon_Throws(string ammo)
		{
			var element = Mech();
			element.SetAttributeValue("MainWeapon", "");
			element.SetAttributeValue("Ammo", ammo);

			var error = Assert.ThrowsExactly<InvalidDataException>(() => UnitDefinition.FromXml(element));
			StringAssert.Contains(error.Message, "Mech");
			StringAssert.Contains(error.Message, "Ammo");
		}

		[TestMethod]
		public void BundledUnits_OnlyUnitsWithAMainWeaponHaveAmmo()
		{
			// Reads the file itself, so the data stays right even if the load check changes.
			var offenders = TestData.UnitsXml().Root.Elements()
				.Where(e => e.Attribute("MainWeapon").Value == "" && int.Parse(e.Attribute("Ammo").Value) >= 0)
				.Select(e => e.Attribute("Name").Value)
				.ToList();

			CollectionAssert.AreEqual(new string[0], offenders);
		}

		[TestMethod]
		[DataRow("Price")]
		[DataRow("MovementType")]
		[DataRow("CanCapture")]
		[DataRow("Building")]
		public void FromXml_MissingAttribute_ThrowsNamingIt(string attribute)
		{
			var element = Mech();
			element.SetAttributeValue(attribute, null);

			var error = Assert.ThrowsExactly<InvalidDataException>(() => UnitDefinition.FromXml(element));
			StringAssert.Contains(error.Message, "Mech");
			StringAssert.Contains(error.Message, attribute);
		}

		[TestMethod]
		public void FromXml_MissingName_Throws()
		{
			var element = Mech();
			element.SetAttributeValue("Name", null);

			Assert.ThrowsExactly<InvalidDataException>(() => UnitDefinition.FromXml(element));
		}

		[TestMethod]
		[DataRow("Price", "cheap")]
		[DataRow("CanCapture", "maybe")]
		[DataRow("MovementType", "Teleport")]
		[DataRow("UnitType", "42")]
		[DataRow("MainWeapon", "Laser")]
		[DataRow("Building", "Castle")]
		public void FromXml_InvalidValue_ThrowsNamingIt(string attribute, string value)
		{
			var element = Mech();
			element.SetAttributeValue(attribute, value);

			var error = Assert.ThrowsExactly<InvalidDataException>(() => UnitDefinition.FromXml(element));
			StringAssert.Contains(error.Message, attribute);
			StringAssert.Contains(error.Message, value);
		}
	}
}
