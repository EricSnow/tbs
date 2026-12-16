using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Reading DamageChart.json: defaults per grouping, overrides and mistakes (#90, #100).</summary>
	[TestClass]
	public class DamageChartJsonTests
	{
		private static readonly IReadOnlyDictionary<string, UnitDefinition> Units =
			UnitDefinitionReader.ReadAll(File.ReadAllText(Path.Combine(TestData.Directory, "Units.json")));

		private static Dictionary<(string Attacker, string Defender), (int Main, int Secondary)> Read(string json) =>
			DamageChartReader.Read(json, Units);

		private static string ErrorIn(string json) => Assert.ThrowsExactly<InvalidDataException>(() => Read(json)).Message;

		[TestMethod]
		public void Defaults_ApplyToEachGrouping()
		{
			var chart = Read("{ \"Tank\": { \"defaultLand\": \"55/10\", \"defaultSea\": \"9/-\", \"defaultAir\": \"-/5\" } }");

			Assert.AreEqual((55, 10), chart[("Tank", "Infantry")]);
			Assert.AreEqual((55, 10), chart[("Tank", "War Tank")]);
			Assert.AreEqual((9, -1), chart[("Tank", "Battleship")], "Ship is sea");
			Assert.AreEqual((9, -1), chart[("Tank", "Lander")], "Transport is sea");
			Assert.AreEqual((-1, 5), chart[("Tank", "Fighter")]);
		}

		[TestMethod]
		public void Against_OverridesTheDefault()
		{
			var chart = Read("{ \"Tank\": { \"defaultLand\": \"55/10\", \"against\": { \"Infantry\": \"0/75\", \"Recon\": \"-\", \"Fighter\": \"1/2\" } } }");

			Assert.AreEqual((0, 75), chart[("Tank", "Infantry")]);
			Assert.AreEqual(DamageChartReader.None, chart[("Tank", "Recon")], "\"-\" overrides: can't attack it");
			Assert.AreEqual((1, 2), chart[("Tank", "Fighter")], "even where the grouping has no default");
			Assert.AreEqual((55, 10), chart[("Tank", "Mech")]);
		}

		[TestMethod]
		public void EmptyNullOrMissingValues_FallBack()
		{
			var chart = Read("{ \"Tank\": { \"defaultLand\": \"55/10\", \"defaultSea\": \"\", \"defaultAir\": null, \"against\": { \"Infantry\": \" \", \"Mech\": null } } }");

			Assert.AreEqual((55, 10), chart[("Tank", "Infantry")], "empty: the default");
			Assert.AreEqual((55, 10), chart[("Tank", "Mech")], "null: the default");
			Assert.AreEqual((55, 10), chart[("Tank", "Recon")], "missing: the default");
			Assert.AreEqual(DamageChartReader.None, chart[("Tank", "Gunboat")], "empty default: can't attack");
			Assert.AreEqual(DamageChartReader.None, chart[("Tank", "Bomber")], "null default: can't attack");
		}

		[TestMethod]
		public void AUnitThatIsntAnAttacker_CantAttackAnything()
		{
			var chart = Read("{}");

			Assert.AreEqual(Units.Count * Units.Count, chart.Count, "every pair is in the chart");
			Assert.IsTrue(chart.Values.All(v => v == DamageChartReader.None));
		}

		[TestMethod]
		public void CommentsAndTrailingCommas_AreAllowed()
		{
			Assert.AreEqual((1, 2), Read("{ // chart\n \"Tank\": { \"defaultLand\": \"1/2\", }, }")[("Tank", "Mech")]);
		}

		[TestMethod]
		[DataRow("55/0", 55, 0)]
		[DataRow("-/45", -1, 45)]
		[DataRow("70/-", 70, -1)]
		[DataRow("0/0", 0, 0)]
		[DataRow(" 55 / 0 ", 55, 0)]
		[DataRow("-", -1, -1)]
		[DataRow("-/-", -1, -1)]
		public void AValue_IsMainAndSecondary(string text, int main, int secondary)
		{
			Assert.AreEqual((main, secondary), Read("{ \"Tank\": { \"defaultLand\": \"9/9\", \"against\": { \"Mech\": \"" + text + "\" } } }")[("Tank", "Mech")]);
		}

		[TestMethod]
		[DataRow("\"55\"")]
		[DataRow("\"55/0/1\"")]
		[DataRow("\"a/b\"")]
		[DataRow("\"-5/0\"")]
		[DataRow("\"1.5/0\"")]
		[DataRow("\"55/\"")]
		[DataRow("55")]
		[DataRow("true")]
		public void AnythingElse_IsReportedWithWhereItIs(string json)
		{
			const string Help = " isn't a damage value. Write \"main/secondary\", such as \"55/0\" or \"-/45\", or \"-\" when it can't attack.";

			Assert.AreEqual("DamageChart.json: 'Tank' against 'Mech': " + json + Help, ErrorIn("{ \"Tank\": { \"against\": { \"Mech\": " + json + " } } }"));
			Assert.AreEqual("DamageChart.json: 'Tank', defaultSea: " + json + Help, ErrorIn("{ \"Tank\": { \"defaultSea\": " + json + " } }"));
		}

		[TestMethod]
		public void ABadDefault_IsReported_EvenIfNoDefenderUsesIt()
		{
			// Every sea unit has its own value, so defaultSea is never needed.
			var sea = string.Join(", ", Units.Values.Where(u => u.MovementType == MoveType.Ship || u.MovementType == MoveType.Transport)
				.Select(u => "\"" + u.Name + "\": \"1/1\""));

			StringAssert.Contains(ErrorIn("{ \"Tank\": { \"defaultSea\": \"oops\", \"against\": { " + sea + " } } }"), "defaultSea");
		}

		[TestMethod]
		public void Structure()
		{
			Assert.AreEqual("DamageChart.json must be an object, { ... }, not [].", ErrorIn("[]"));
			Assert.AreEqual("DamageChart.json: 'Tank' must be an object, { ... }, not \"1/1\".", ErrorIn("{ \"Tank\": \"1/1\" }"));
			Assert.AreEqual("DamageChart.json: 'Tank', against must be an object, { ... }, not [].", ErrorIn("{ \"Tank\": { \"against\": [] } }"));
			Assert.AreEqual("DamageChart.json: 'Tank' has an unknown property \"defaultLnd\". Use defaultLand, defaultSea, defaultAir, against.",
				ErrorIn("{ \"Tank\": { \"defaultLnd\": \"1/1\" } }"));
			StringAssert.StartsWith(ErrorIn("{\n\"Tank\" }"), "DamageChart.json: line 2 isn't valid JSON: ");
		}

		[TestMethod]
		public void Types_MustBeUnits()
		{
			Assert.AreEqual("DamageChart.json names 'Dragon', which is not a unit in Units.json.", ErrorIn("{ \"Dragon\": {} }"));
			Assert.AreEqual("DamageChart.json: 'Tank', against names 'Dragon', which is not a unit in Units.json.",
				ErrorIn("{ \"Tank\": { \"against\": { \"Dragon\": \"1/1\" } } }"));
		}

		[TestMethod]
		public void Duplicates_AreRefused()
		{
			Assert.AreEqual("DamageChart.json has \"Tank\" twice.", ErrorIn("{ \"Tank\": {}, \"Tank\": {} }"));
			Assert.AreEqual("DamageChart.json: 'Tank', against has \"Mech\" twice.", ErrorIn("{ \"Tank\": { \"against\": { \"Mech\": \"1/1\", \"Mech\": \"\" } } }"));
		}

		[TestMethod]
		public void TheShippedFile_ListsEveryUnitAsAnAttacker()
		{
			var attackers = JsonNode.Parse(Json(), null, TestData.JsonOptions).AsObject().Select(a => a.Key).ToList();

			CollectionAssert.AreEquivalent(Units.Keys.ToList(), attackers, "units that can't attack are listed too, with \"-\" defaults");
		}

		/// <summary>Temporary (#100): the new file has the old one's values. Goes with DamageChart.xml.</summary>
		[TestMethod]
		public void DamageChartJson_IsTheSameAsDamageChartXml()
		{
			var old = DamageChart.Read(TestData.DamageChartXml(), Units);

			CollectionAssert.AreEquivalent(old.ToList(), Read(Json()).ToList());
			Assert.AreEqual(729, old.Count);
		}

		private static string Json() => File.ReadAllText(Path.Combine(TestData.Directory, "DamageChart.json"));
	}
}
