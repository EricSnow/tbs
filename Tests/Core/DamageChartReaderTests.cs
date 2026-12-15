using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Reading DamageChart.xml: defaults per grouping, overrides and mistakes (#90).</summary>
	[TestClass]
	public class DamageChartReaderTests
	{
		private static readonly IReadOnlyDictionary<string, UnitDefinition> Units =
			TestData.UnitsXml().Root.Elements().Select(UnitDefinition.FromXml).ToDictionary(d => d.Name);

		private static Dictionary<(string Attacker, string Defender), (int Main, int Secondary)> Read(string body) =>
			DamageChart.Read(XDocument.Parse("<DamageChart>" + body + "</DamageChart>"), Units);

		private static string ErrorIn(string body) => Assert.ThrowsExactly<InvalidDataException>(() => Read(body)).Message;

		[TestMethod]
		public void Defaults_ApplyToEachGrouping()
		{
			var chart = Read("<Attacker Type=\"Tank\" DefaultLand=\"55/10\" DefaultSea=\"9/-\" DefaultAir=\"-/5\" />");

			Assert.AreEqual((55, 10), chart[("Tank", "Infantry")]);
			Assert.AreEqual((55, 10), chart[("Tank", "War Tank")]);
			Assert.AreEqual((9, -1), chart[("Tank", "Battleship")], "Ship is sea");
			Assert.AreEqual((9, -1), chart[("Tank", "Lander")], "Transport is sea");
			Assert.AreEqual((-1, 5), chart[("Tank", "Fighter")]);
		}

		[TestMethod]
		public void Against_OverridesTheDefault()
		{
			var chart = Read("<Attacker Type=\"Tank\" DefaultLand=\"55/10\">"
				+ "<Against Type=\"Infantry\" Damage=\"0/75\" />"
				+ "<Against Type=\"Recon\" Damage=\"-\" />"
				+ "<Against Type=\"Fighter\" Damage=\"1/2\" />"
				+ "</Attacker>");

			Assert.AreEqual((0, 75), chart[("Tank", "Infantry")]);
			Assert.AreEqual(DamageChart.None, chart[("Tank", "Recon")], "\"-\" overrides: can't attack it");
			Assert.AreEqual((1, 2), chart[("Tank", "Fighter")], "even where the grouping has no default");
			Assert.AreEqual((55, 10), chart[("Tank", "Mech")]);
		}

		[TestMethod]
		public void EmptyOrMissingValues_FallBack()
		{
			var chart = Read("<Attacker Type=\"Tank\" DefaultLand=\"55/10\" DefaultSea=\"\" DefaultAir=\" \">"
				+ "<Against Type=\"Infantry\" Damage=\"\" />"
				+ "<Against Type=\"Mech\" />"
				+ "</Attacker>");

			Assert.AreEqual((55, 10), chart[("Tank", "Infantry")], "empty: the default");
			Assert.AreEqual((55, 10), chart[("Tank", "Mech")], "missing: the default");
			Assert.AreEqual(DamageChart.None, chart[("Tank", "Gunboat")], "empty default: can't attack");
			Assert.AreEqual(DamageChart.None, chart[("Tank", "Bomber")]);
		}

		[TestMethod]
		public void AUnitWithNoAttackerLine_CantAttackAnything()
		{
			var chart = Read("");

			Assert.AreEqual(Units.Count * Units.Count, chart.Count, "every pair is in the chart");
			Assert.IsTrue(chart.Values.All(v => v == DamageChart.None));
		}

		[TestMethod]
		[DataRow("55/0", 55, 0)]
		[DataRow("-/45", -1, 45)]
		[DataRow("70/-", 70, -1)]
		[DataRow("0/0", 0, 0)]
		[DataRow(" 55 / 0 ", 55, 0)]
		[DataRow("-", -1, -1)]
		[DataRow("-/-", -1, -1)]
		public void Value_ReadsMainAndSecondary(string text, int main, int secondary)
		{
			Assert.AreEqual((main, secondary), DamageChart.Value(text, "here"));
		}

		[TestMethod]
		[DataRow("55")]
		[DataRow("55/0/1")]
		[DataRow("a/b")]
		[DataRow("-5/0")]
		[DataRow("1.5/0")]
		[DataRow("55/")]
		public void Value_RefusesAnythingElse(string text)
		{
			var error = Assert.ThrowsExactly<InvalidDataException>(() => DamageChart.Value(text, "'Tank' against 'Mech'"));
			Assert.AreEqual("DamageChart.xml: 'Tank' against 'Mech': \"" + text + "\" isn't a damage value. "
				+ "Write main/secondary, such as \"55/0\" or \"-/45\", or \"-\" when it can't attack.", error.Message);
		}

		[TestMethod]
		public void Errors_SayWhere()
		{
			StringAssert.Contains(ErrorIn("<Attacker Type=\"Tank\" DefaultSea=\"lots\" />"), "'Tank', DefaultSea: \"lots\"");
			StringAssert.Contains(ErrorIn("<Attacker Type=\"Tank\"><Against Type=\"Mech\" Damage=\"x\" /></Attacker>"), "'Tank' against 'Mech': \"x\"");
		}

		[TestMethod]
		public void ABadDefault_IsReported_EvenIfNoDefenderUsesIt()
		{
			// Every sea unit has its own line, so DefaultSea is never needed.
			var sea = string.Concat(Units.Values.Where(u => u.MovementType == MoveType.Ship || u.MovementType == MoveType.Transport)
				.Select(u => "<Against Type=\"" + u.Name + "\" Damage=\"1/1\" />"));

			StringAssert.Contains(ErrorIn("<Attacker Type=\"Tank\" DefaultSea=\"oops\">" + sea + "</Attacker>"), "DefaultSea");
		}

		[TestMethod]
		public void Structure()
		{
			Assert.AreEqual("DamageChart.xml: the root must be <DamageChart>.",
				Assert.ThrowsExactly<InvalidDataException>(() => DamageChart.Read(XDocument.Parse("<Units />"), Units)).Message);
			Assert.AreEqual("DamageChart.xml: <Unit> can't be in <DamageChart>; only <Attacker>.", ErrorIn("<Unit />"));
			Assert.AreEqual("DamageChart.xml: <Damage> can't be in <Attacker Type=\"Tank\">; only <Against>.",
				ErrorIn("<Attacker Type=\"Tank\"><Damage /></Attacker>"));
		}

		[TestMethod]
		public void UnknownAttributes_AreRefused()
		{
			Assert.AreEqual("DamageChart.xml: <Attacker> has an unknown attribute 'DefaultLnd'. Use Type, DefaultLand, DefaultSea, DefaultAir.",
				ErrorIn("<Attacker Type=\"Tank\" DefaultLnd=\"1/1\" />"));
			Assert.AreEqual("DamageChart.xml: <Against> has an unknown attribute 'Main'. Use Type, Damage.",
				ErrorIn("<Attacker Type=\"Tank\"><Against Type=\"Mech\" Main=\"1\" /></Attacker>"));
		}

		[TestMethod]
		public void Types_MustBeUnits()
		{
			Assert.AreEqual("DamageChart.xml: an <Attacker> has no Type.", ErrorIn("<Attacker DefaultLand=\"1/1\" />"));
			Assert.AreEqual("DamageChart.xml: an <Attacker> names 'Dragon', which is not a unit in Units.xml.", ErrorIn("<Attacker Type=\"Dragon\" />"));
			Assert.AreEqual("DamageChart.xml: an <Against> of 'Tank' names 'Dragon', which is not a unit in Units.xml.",
				ErrorIn("<Attacker Type=\"Tank\"><Against Type=\"Dragon\" Damage=\"1/1\" /></Attacker>"));
			Assert.AreEqual("DamageChart.xml: an <Against> of 'Tank' has no Type.", ErrorIn("<Attacker Type=\"Tank\"><Against Damage=\"1/1\" /></Attacker>"));
		}

		[TestMethod]
		public void Duplicates_AreRefused()
		{
			Assert.AreEqual("DamageChart.xml: 'Tank' is an <Attacker> twice.", ErrorIn("<Attacker Type=\"Tank\" /><Attacker Type=\"Tank\" />"));
			Assert.AreEqual("DamageChart.xml: 'Tank' has two <Against> lines for 'Mech'.",
				ErrorIn("<Attacker Type=\"Tank\"><Against Type=\"Mech\" Damage=\"1/1\" /><Against Type=\"Mech\" /></Attacker>"));
		}

		[TestMethod]
		public void TheShippedFile_ListsEveryUnitAsAnAttacker()
		{
			var attackers = TestData.DamageChartXml().Root.Elements("Attacker").Select(a => (string)a.Attribute("Type")).ToList();

			CollectionAssert.AreEquivalent(Units.Keys.ToList(), attackers, "units that can't attack are listed too, with \"-\" defaults");
		}
	}
}
