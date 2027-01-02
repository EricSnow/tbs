using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Session;
using TBS.UI;

namespace TBS.Tests.UI
{
	/// <summary>The day limit (#234) and the capture limit (#235) chosen when starting a game.</summary>
	[TestClass]
	public class MatchRuleChoicesTests
	{
		[TestInitialize]
		public void SetUp() => TestData.UseEnglish();

		[TestMethod]
		public void NoDayLimit_ToStartWith()
		{
			var choices = new MatchRuleChoices();

			Assert.IsNull(choices.DayLimit);
			Assert.AreEqual("Day limit: None", choices.DayLimitLine);
			Assert.AreEqual(MatchRules.None, choices.Rules);
		}

		[TestMethod]
		[DataRow(1, 10)]
		[DataRow(2, 15)]
		[DataRow(3, 20)]
		[DataRow(4, 30)]
		public void Stepping_GoesThroughTheLimits(int steps, int expected)
		{
			var choices = new MatchRuleChoices();

			for (var i = 0; i < steps; ++i)
				choices.StepDayLimit(1);

			Assert.AreEqual(expected, choices.DayLimit);
			Assert.AreEqual($"Day limit: {expected}", choices.DayLimitLine);
			Assert.AreEqual(new MatchRules(expected), choices.Rules);
		}

		[TestMethod]
		public void Stepping_WrapsAroundBothWays()
		{
			var choices = new MatchRuleChoices();

			choices.StepDayLimit(-1);
			Assert.AreEqual(30, choices.DayLimit);

			choices.StepDayLimit(1);
			Assert.IsNull(choices.DayLimit);
		}

		// ---- Capture limit (#235) ----

		/// <summary>A map's buildings: <paramref name="count"/> cities on a 10 × 10 map, the rest empty.</summary>
		private static Building[,] Buildings(int count)
		{
			var buildings = new Building[10, 10];
			for (var i = 0; i < count; ++i)
				buildings[i / 10, i % 10] = new Building(BuildingType.City, null, new Point(i % 10, i / 10));
			return buildings;
		}

		[TestMethod]
		public void NoCaptureLimit_ToStartWith()
		{
			var choices = new MatchRuleChoices();

			Assert.IsNull(choices.CaptureLimit);
			Assert.AreEqual("Capture limit: None", choices.CaptureLimitLine);
			CollectionAssert.AreEqual(new int?[] { null, 10, 15, 20, 25 }, choices.OfferedCaptureLimits.ToList());
		}

		[TestMethod]
		[DataRow(1, 10)]
		[DataRow(2, 15)]
		[DataRow(3, 20)]
		[DataRow(4, 25)]
		public void SteppingTheCaptureLimit_GoesThroughTheLimits(int steps, int expected)
		{
			var choices = new MatchRuleChoices();
			choices.StepDayLimit(1);

			for (var i = 0; i < steps; ++i)
				choices.StepCaptureLimit(1);

			Assert.AreEqual(expected, choices.CaptureLimit);
			Assert.AreEqual($"Capture limit: {expected}", choices.CaptureLimitLine);
			Assert.AreEqual(new MatchRules(10, expected), choices.Rules);
		}

		[TestMethod]
		public void SteppingTheCaptureLimit_WrapsAroundBothWays()
		{
			var choices = new MatchRuleChoices();

			choices.StepCaptureLimit(-1);
			Assert.AreEqual(25, choices.CaptureLimit);

			choices.StepCaptureLimit(1);
			Assert.IsNull(choices.CaptureLimit);
		}

		[TestMethod]
		[DataRow(0, new int[0])]
		[DataRow(9, new int[0])]
		[DataRow(10, new[] { 10 })]
		[DataRow(19, new[] { 10, 15 })]
		[DataRow(25, new[] { 10, 15, 20, 25 })]
		[DataRow(100, new[] { 10, 15, 20, 25 })]
		public void LimitsAboveTheMapsBuildings_AreLeftOut(int buildings, int[] expected)
		{
			var choices = new MatchRuleChoices();

			choices.ForMap(Buildings(buildings));

			CollectionAssert.AreEqual(new int?[] { null }.Concat(expected.Select(l => (int?)l)).ToList(), choices.OfferedCaptureLimits.ToList());
		}

		[TestMethod]
		public void AMapThatCantBeRead_GetsEveryLimit()
		{
			var choices = new MatchRuleChoices();
			choices.ForMap(Buildings(12));

			choices.ForMap(null);

			Assert.AreEqual(5, choices.OfferedCaptureLimits.Count);
		}

		[TestMethod]
		public void SteppingOnAMapWithFewBuildings_WrapsAtItsHighestLimit()
		{
			var choices = new MatchRuleChoices();
			choices.ForMap(Buildings(16));

			choices.StepCaptureLimit(-1);
			Assert.AreEqual(15, choices.CaptureLimit);

			choices.StepCaptureLimit(1);
			Assert.IsNull(choices.CaptureLimit);
		}

		[TestMethod]
		public void AChoiceTheNextMapDoesntAllow_BecomesItsHighestLimit()
		{
			var choices = new MatchRuleChoices();
			choices.StepCaptureLimit(-1);
			Assert.AreEqual(25, choices.CaptureLimit);

			choices.ForMap(Buildings(12));
			Assert.AreEqual(10, choices.CaptureLimit);
			Assert.AreEqual(new MatchRules(null, 10), choices.Rules);

			choices.ForMap(Buildings(5));
			Assert.IsNull(choices.CaptureLimit);
		}

		[TestMethod]
		public void AChoiceTheNextMapAllows_IsKept()
		{
			var choices = new MatchRuleChoices();
			choices.StepCaptureLimit(1);

			choices.ForMap(Buildings(30));

			Assert.AreEqual(10, choices.CaptureLimit);
		}
	}
}
