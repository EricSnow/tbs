using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Session.Actions;

namespace TBS.Tests.Core.Actions
{
	[TestClass]
	public class AttackActionTests : UnitActionTestBase
	{
		private readonly AttackAction _action = new AttackAction();

		[TestMethod]
		public void IsOffered_OnAnEnemyInReach()
		{
			Board.AddUnit("Infantry", Blue, 3, 0);

			Assert.IsTrue(IsOffered(_action, Board.AddUnit("Infantry", Red, 0, 0), 3, 0));
		}

		[TestMethod]
		public void IsOffered_IndirectUnit_OnlyOnAnEnemyInRange()
		{
			Board.AddUnit("Infantry", Blue, 1, 0);
			Board.AddUnit("Infantry", Blue, 2, 0);
			var artillery = Board.AddUnit("Artillery", Red, 0, 0);

			Assert.IsTrue(IsOffered(_action, artillery, 2, 0));
			Assert.IsFalse(IsOffered(_action, artillery, 1, 0), "too close");
		}

		[TestMethod]
		public void IsOffered_OnItsOwnTile_OnlyWithAnEnemyInRange()
		{
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);
			Assert.IsFalse(IsOffered(_action, infantry, 0, 0));

			Board.AddUnit("Infantry", Blue, 1, 0);
			Assert.IsTrue(IsOffered(_action, infantry, 0, 0));
		}

		[TestMethod]
		public void IsOffered_OnItsOwnTile_NotWhereItCanCapture()
		{
			Board.AddUnit("Infantry", Blue, 1, 0);
			Board.AddBuilding("City", Blue, 0, 0);

			Assert.IsFalse(IsOffered(_action, Board.AddUnit("Infantry", Red, 0, 0), 0, 0));
		}

		[TestMethod]
		public void IsOffered_NotOnAFreeTileOrAFriend()
		{
			Board.AddUnit("Infantry", Blue, 1, 1);
			Board.AddUnit("Infantry", Red, 0, 1).Life = 50;
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);

			Assert.IsFalse(IsOffered(_action, infantry, 1, 0));
			Assert.IsFalse(IsOffered(_action, infantry, 0, 1));
		}
	}
}
