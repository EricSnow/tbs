using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Session.Actions;

namespace TBS.Tests.Core.Actions
{
	[TestClass]
	public class MergeActionTests : UnitActionTestBase
	{
		private readonly MergeAction _action = new MergeAction();

		[TestMethod]
		public void IsOffered_OnlyOnADamagedFriendOfItsType()
		{
			Board.AddUnit("Infantry", Red, 1, 0).Life = 50;
			Board.AddUnit("Infantry", Red, 0, 1);
			Board.AddUnit("Infantry", Blue, 1, 1).Life = 50;
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);

			Assert.IsTrue(IsOffered(_action, infantry, 1, 0));
			Assert.IsFalse(IsOffered(_action, infantry, 0, 1), "full life");
			Assert.IsFalse(IsOffered(_action, infantry, 1, 1), "an enemy");
			Assert.IsFalse(IsOffered(_action, infantry, 0, 0), "itself");
			Assert.IsFalse(IsOffered(_action, infantry, 2, 0), "a free tile");
		}
	}
}
