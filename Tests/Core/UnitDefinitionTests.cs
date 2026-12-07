using System.IO;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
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
			Assert.AreEqual("Factory", mech.Building);
		}

		[TestMethod]
		public void FromXml_EmptyWeapon_IsNone()
		{
			var element = Mech();
			element.SetAttributeValue("MainWeapon", "");

			Assert.AreEqual(Weapon.None, UnitDefinition.FromXml(element).MainWeapon);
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
