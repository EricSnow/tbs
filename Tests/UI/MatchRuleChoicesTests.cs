using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Session;
using TBS.UI;

namespace TBS.Tests.UI
{
	/// <summary>The day limit chosen when starting a game (#234).</summary>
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
	}
}
