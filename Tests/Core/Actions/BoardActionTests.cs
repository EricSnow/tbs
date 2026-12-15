using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Session.Actions;

namespace TBS.Tests.Core.Actions
{
	[TestClass]
	public class BoardActionTests : UnitActionTestBase
	{
		private readonly BoardAction _action = new BoardAction();

		[TestMethod]
		public void IsOffered_OnAFriendlyCarrierForItsType()
		{
			Board.AddUnit("Rig", Red, 1, 0);

			Assert.IsTrue(IsOffered(_action, Board.AddUnit("Infantry", Red, 0, 0), 1, 0));
			Assert.IsFalse(IsOffered(_action, Board.AddUnit("Tank", Red, 0, 1), 1, 0), "a Rig doesn't carry tanks");
		}

		[TestMethod]
		public void IsOffered_NotOnAnEnemyCarrierOrAFreeTile()
		{
			Board.AddUnit("Rig", Blue, 1, 0);
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);

			Assert.IsFalse(IsOffered(_action, infantry, 1, 0));
			Assert.IsFalse(IsOffered(_action, infantry, 0, 1));
		}
	}
}
