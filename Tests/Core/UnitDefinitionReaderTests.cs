using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Reading Units.json: every property, defaults and mistakes (#100).</summary>
	[TestClass]
	public class UnitDefinitionReaderTests
	{
		private static JsonObject Mech() => JsonNode.Parse(
			"{ \"price\": 2500, \"gas\": 70, \"movementType\": \"Bazooka\", \"movementDistance\": 2, \"unitType\": \"Infantry\", \"vision\": 2, "
			+ "\"mainWeapon\": \"Bazooka\", \"secondaryWeapon\": \"MachineGun\", \"ammo\": 3, \"attackRangeMin\": 1, \"attackRangeMax\": 4, "
			+ "\"canCapture\": true, \"building\": \"Factory\" }").AsObject();

		/// <summary>The Mech with one property at another value, given as JSON.</summary>
		private static JsonObject MechWith(string property, string json)
		{
			var mech = Mech();
			mech[property] = JsonNode.Parse(json);
			return mech;
		}

		private static UnitDefinition Read(JsonObject mech) =>
			UnitDefinitionReader.ReadAll(new JsonObject { ["Mech"] = mech, ["Bike"] = Mech() }.ToJsonString())["Mech"];

		private static string ErrorIn(string json) =>
			Assert.ThrowsExactly<InvalidDataException>(() => UnitDefinitionReader.ReadAll(json)).Message;

		private static string ErrorIn(JsonObject mech) => Assert.ThrowsExactly<InvalidDataException>(() => Read(mech)).Message;

		[TestMethod]
		public void ReadsEveryRequiredProperty()
		{
			var mech = Read(Mech());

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
			Assert.AreEqual(4, mech.AttackRangeMax);
			Assert.IsTrue(mech.CanCapture);
			Assert.AreEqual(BuildingType.Factory, mech.Building);
		}

		[TestMethod]
		public void OptionalProperties_LeftOut_AreAnOrdinaryUnit()
		{
			var mech = Read(Mech());

			Assert.AreEqual(1, mech.CarrySize);
			Assert.AreEqual(0, mech.CarryCapacity);
			Assert.AreEqual(0, mech.CanCarry.Count);
			Assert.IsFalse(mech.CanCarryType("Infantry"));
			Assert.IsFalse(mech.DestroyedAfterAttacking);
			Assert.IsFalse(mech.DestroyedWhenAttacked);
			Assert.IsFalse(mech.ResuppliesAdjacent);
			Assert.AreEqual(0, mech.GasPerDay);
		}

		[TestMethod]
		public void ReadsTheCarryProperties()
		{
			var mech = Mech();
			mech["carrySize"] = 2;
			mech["carryCapacity"] = 3;
			mech["canCarry"] = new JsonArray("Mech", "Bike");

			var read = Read(mech);

			Assert.AreEqual(2, read.CarrySize);
			Assert.AreEqual(3, read.CarryCapacity);
			CollectionAssert.AreEqual(new[] { "Mech", "Bike" }, read.CanCarry.ToArray());
			Assert.IsTrue(read.CanCarryType("Bike"));
			Assert.IsFalse(read.CanCarryType("Tank"));
		}

		[TestMethod]
		public void ReadsTheOneShotFlags()
		{
			Assert.IsTrue(Read(MechWith("destroyedAfterAttacking", "true")).DestroyedAfterAttacking);
			Assert.IsTrue(Read(MechWith("destroyedWhenAttacked", "true")).DestroyedWhenAttacked);
		}

		[TestMethod]
		public void ReadsResuppliesAdjacent()
		{
			Assert.IsTrue(Read(MechWith("resuppliesAdjacent", "true")).ResuppliesAdjacent);
		}

		[TestMethod]
		public void ReadsGasPerDay()
		{
			Assert.AreEqual(5, Read(MechWith("gasPerDay", "5")).GasPerDay);
		}

		[TestMethod]
		public void Null_IsNoWeaponOrNoBuilding()
		{
			var mech = MechWith("mainWeapon", "null");
			mech["secondaryWeapon"] = null;
			mech["building"] = null;
			mech["ammo"] = -1;

			var read = Read(mech);

			Assert.AreEqual(Weapon.None, read.MainWeapon);
			Assert.AreEqual(Weapon.None, read.SecondaryWeapon);
			Assert.IsNull(read.Building);
		}

		[TestMethod]
		public void CommentsTrailingCommasAndAnyCase_AreAllowed()
		{
			var json = "{ // the units\n \"Mech\": " + MechWith("movementType", "\"bazooka\"").ToJsonString().Replace("}", ", }") + ", /* no more */ }";

			Assert.AreEqual(MoveType.Bazooka, UnitDefinitionReader.ReadAll(json)["Mech"].MovementType);
		}

		[TestMethod]
		public void Units_KeepTheFilesOrder()
		{
			var json = new JsonObject { ["Mech"] = Mech(), ["Bike"] = Mech(), ["Artillery"] = Mech() }.ToJsonString();

			CollectionAssert.AreEqual(new[] { "Mech", "Bike", "Artillery" }, UnitDefinitionReader.ReadAll(json).Keys.ToArray());
		}

		[TestMethod]
		[DataRow("price", "\"cheap\"", "a whole number")]
		[DataRow("price", "\"2500\"", "a whole number")]
		[DataRow("gas", "1.5", "a whole number")]
		[DataRow("vision", "null", "a whole number")]
		[DataRow("canCapture", "\"true\"", "true or false")]
		[DataRow("destroyedAfterAttacking", "\"sometimes\"", "true or false")]
		[DataRow("destroyedWhenAttacked", "1", "true or false")]
		[DataRow("resuppliesAdjacent", "\"yes\"", "true or false")]
		[DataRow("unitType", "\"Boat\"", "one of Infantry, Vehicle, Ship, Sub, Helicopter, Air")]
		[DataRow("unitType", "\"1\"", "one of Infantry, Vehicle, Ship, Sub, Helicopter, Air")]
		[DataRow("unitType", "1", "one of Infantry, Vehicle, Ship, Sub, Helicopter, Air")]
		[DataRow("movementType", "null", "one of Infantry, Bazooka, TireA, TireB, Tank, Transport, Ship, Air")]
		[DataRow("building", "\"Castle\"", "one of Headquarter, City, Factory, Port, Airport")]
		[DataRow("carrySize", "0", "1 or more")]
		[DataRow("carrySize", "\"big\"", "a whole number")]
		[DataRow("carryCapacity", "-1", "0 or more")]
		[DataRow("gasPerDay", "-1", "0 or more")]
		[DataRow("canCarry", "\"Bike\"", "a list of unit names, such as [ \"Infantry\", \"Mech\" ]")]
		[DataRow("canCarry", "[1]", "a list of unit names, such as [ \"Infantry\", \"Mech\" ]")]
		public void AWrongValue_IsReportedWithWhatItMustBe(string property, string json, string expected)
		{
			Assert.AreEqual($"Units.json: unit 'Mech': \"{property}\" must be {expected}, not {json}.", ErrorIn(MechWith(property, json)));
		}

		[TestMethod]
		public void AnUnknownWeapon_IsReported()
		{
			StringAssert.StartsWith(ErrorIn(MechWith("mainWeapon", "\"Laser\"")), "Units.json: unit 'Mech': \"mainWeapon\" must be one of None, MachineGun, ");
		}

		[TestMethod]
		public void AMissingProperty_IsReported()
		{
			foreach (var property in Mech().Select(p => p.Key))
			{
				var mech = Mech();
				mech.Remove(property);
				Assert.AreEqual($"Units.json: unit 'Mech' has no \"{property}\".", ErrorIn(mech));
			}
		}

		[TestMethod]
		public void AnUnknownProperty_IsReported()
		{
			StringAssert.StartsWith(ErrorIn(MechWith("carySize", "2")), "Units.json: unit 'Mech' has an unknown property \"carySize\". Use price, gas, ");
		}

		[TestMethod]
		[DataRow("carryCapacity", "2")]
		[DataRow("canCarry", "[\"Bike\"]")]
		public void CarryCapacityAndCanCarry_GoTogether(string property, string json)
		{
			Assert.AreEqual("Units.json: unit 'Mech' needs both a \"carryCapacity\" and \"canCarry\", or neither.", ErrorIn(MechWith(property, json)));
		}

		[TestMethod]
		[DataRow(0)]
		[DataRow(3)]
		public void AmmoWithoutAMainWeapon_IsReported(int ammo)
		{
			var mech = MechWith("mainWeapon", "null");
			mech["ammo"] = ammo;

			Assert.AreEqual("Units.json: unit 'Mech' has \"ammo\" but no \"mainWeapon\"; use \"ammo\": -1.", ErrorIn(mech));
		}

		[TestMethod]
		public void CarryingAnUnknownUnit_IsReported()
		{
			var mech = MechWith("canCarry", "[\"Bike\", \"Dragon\"]");
			mech["carryCapacity"] = 2;

			Assert.AreEqual("Units.json: unit 'Mech' can carry 'Dragon', which is not a unit.", ErrorIn(mech));
		}

		[TestMethod]
		public void Structure()
		{
			Assert.AreEqual("Units.json must be an object, { ... }, not [].", ErrorIn("[]"));
			Assert.AreEqual("Units.json: unit 'Mech' must be an object, { ... }, not 3.", ErrorIn("{ \"Mech\": 3 }"));
			var mech = Mech().ToJsonString();
			Assert.AreEqual("Units.json has \"Mech\" twice.", ErrorIn($"{{ \"Mech\": {mech}, \"Mech\": {mech} }}"));
			Assert.AreEqual("Units.json: unit 'Mech' has \"price\" twice.", ErrorIn("{ \"Mech\": { \"price\": 1, \"price\": 2 } }"));
		}

		[TestMethod]
		public void InvalidJson_IsReportedWithItsLine()
		{
			StringAssert.StartsWith(ErrorIn("{\n  \"Mech\": {\n    \"price\" 2500\n  }\n}"), "Units.json: line 3 isn't valid JSON: ");
			StringAssert.StartsWith(ErrorIn(""), "Units.json: line 1 isn't valid JSON: ");
		}

		[TestMethod]
		public void BundledUnits_OnlyTheRigResuppliesAdjacentUnits()
		{
			var suppliers = TestData.UnitsJson()
				.Where(u => u.Value["resuppliesAdjacent"] != null)
				.Select(u => u.Key)
				.ToList();

			CollectionAssert.AreEqual(new[] { "Rig" }, suppliers);
		}

		[TestMethod]
		public void BundledUnits_OnlyAircraftUseGasEveryDay()
		{
			var units = TestData.UnitsJson()
				.Where(u => u.Value["gasPerDay"] != null)
				.ToDictionary(u => u.Key, u => (string)u.Value["unitType"]);

			CollectionAssert.AreEquivalent(new[] { "Battle Copter", "Transport Copter", "Seaplane", "Duster", "Fighter", "Bomber" }, units.Keys);
			CollectionAssert.AreEquivalent(new[] { "Helicopter", "Air" }, units.Values.Distinct().ToList());
		}

		[TestMethod]
		public void BundledUnits_OnlyUnitsWithAMainWeaponHaveAmmo()
		{
			// Reads the file itself, so the data stays right even if the load check changes.
			var offenders = TestData.UnitsJson()
				.Where(u => u.Value["mainWeapon"] == null && (int)u.Value["ammo"] >= 0)
				.Select(u => u.Key)
				.ToList();

			CollectionAssert.AreEqual(new string[0], offenders);
		}
	}
}
