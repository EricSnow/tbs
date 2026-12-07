using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class CycleTests
	{
		[TestMethod]
		public void Step_MovesWithinTheRange()
		{
			Assert.AreEqual(6, Cycle.Step(5, 1, 5, 30));
			Assert.AreEqual(29, Cycle.Step(30, -1, 5, 30));
		}

		[TestMethod]
		public void Step_WrapsAtBothEnds()
		{
			Assert.AreEqual(5, Cycle.Step(30, 1, 5, 30));
			Assert.AreEqual(30, Cycle.Step(5, -1, 5, 30));
			Assert.AreEqual(1, Cycle.Step(4, 1, 1, 4));
			Assert.AreEqual(4, Cycle.Step(1, -1, 1, 4));
		}

		[TestMethod]
		public void Step_HandlesBigSteps()
		{
			Assert.AreEqual(2, Cycle.Step(1, 9, 1, 4));
			Assert.AreEqual(4, Cycle.Step(1, -9, 1, 4));
		}
	}
}
