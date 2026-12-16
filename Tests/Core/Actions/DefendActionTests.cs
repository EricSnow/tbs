using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Session.Actions;

namespace TBS.Tests.Core.Actions
{
	[TestClass]
	public class DefendActionTests : UnitActionTestBase
	{
		private readonly DefendAction _action = new DefendAction();

		[TestMethod]
		public void IsOffered_OnlyOnItsOwnTile()
		{
			Board.AddUnit("Infantry", Red, 0, 1).Life = 50;
			Board.AddUnit("Infantry", Blue, 1, 1);
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);

			Assert.IsTrue(IsOffered(_action, infantry, 0, 0));
			Assert.IsFalse(IsOffered(_action, infantry, 2, 0), "a free tile");
			Assert.IsFalse(IsOffered(_action, infantry, 0, 1), "a friend");
			Assert.IsFalse(IsOffered(_action, infantry, 1, 1), "an enemy");
		}

		[TestMethod]
		public void IsOffered_AlsoWhereItCanCapture()
		{
			Board.AddBuilding(BuildingType.City, Blue, 0, 0);

			Assert.IsTrue(IsOffered(_action, Board.AddUnit("Infantry", Red, 0, 0), 0, 0));
		}

		[TestMethod]
		public void Execute_DefendsWhereItIs()
		{
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);
			var session = Select(infantry);

			Assert.IsNull(Execute(_action, session, 0, 0));

			Assert.AreEqual(Point.Zero, infantry.Position);
			Assert.IsTrue(infantry.Moved);
			Assert.IsTrue(infantry.Defending);
			AssertFinished(session);
		}
	}
}
