using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Session.Actions;

namespace TBS.Tests.Core.Actions
{
	[TestClass]
	public class MoveDefendActionTests : UnitActionTestBase
	{
		private readonly MoveDefendAction _action = new MoveDefendAction();

		[TestMethod]
		public void IsOffered_OnlyOnAFreeTile()
		{
			Board.AddBuilding(BuildingType.City, Blue, 1, 0);
			Board.AddUnit("Infantry", Red, 0, 1).Life = 50;
			Board.AddUnit("Infantry", Blue, 1, 1);
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);

			Assert.IsTrue(IsOffered(_action, infantry, 2, 0));
			Assert.IsTrue(IsOffered(_action, infantry, 1, 0), "a building it could also capture");
			Assert.IsFalse(IsOffered(_action, infantry, 0, 0), "its own tile");
			Assert.IsFalse(IsOffered(_action, infantry, 0, 1), "a friend");
			Assert.IsFalse(IsOffered(_action, infantry, 1, 1), "an enemy");
		}

		[TestMethod]
		public void Execute_MovesThereAndDefends()
		{
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);
			var session = Select(infantry);

			Assert.IsNull(Execute(_action, session, 2, 0));

			Assert.AreEqual(new Point(2, 0), infantry.Position);
			Assert.IsTrue(infantry.Moved);
			Assert.IsTrue(infantry.Defending);
			AssertFinished(session);
		}
	}
}
