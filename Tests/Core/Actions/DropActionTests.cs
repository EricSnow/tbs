using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Session.Actions;

namespace TBS.Tests.Core.Actions
{
	[TestClass]
	public class DropActionTests : UnitActionTestBase
	{
		private readonly DropAction _action = new DropAction();

		[TestMethod]
		public void IsOffered_WithUnitsAboard_OnAFreeTileOrItsOwn()
		{
			Board.AddUnit("Infantry", Blue, 1, 1);
			var rig = Board.AddUnit("Rig", Red, 0, 0);
			Aboard("Infantry", rig);

			Assert.IsTrue(IsOffered(_action, rig, 2, 0));
			Assert.IsTrue(IsOffered(_action, rig, 0, 0));
			Assert.IsFalse(IsOffered(_action, rig, 1, 1), "an enemy");
		}

		[TestMethod]
		public void IsOffered_NotWithoutUnitsAboard()
		{
			Assert.IsFalse(IsOffered(_action, Board.AddUnit("Rig", Red, 0, 0), 2, 0));
		}
	}
}
