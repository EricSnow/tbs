using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Session.Actions;

namespace TBS.Tests.Core.Actions
{
	[TestClass]
	public class CaptureActionTests : UnitActionTestBase
	{
		private readonly CaptureAction _action = new CaptureAction();

		[TestMethod]
		public void IsOffered_OnAnEnemyOrNeutralBuilding_EvenUnderTheUnit()
		{
			Board.AddBuilding(BuildingType.City, Blue, 1, 0);
			Board.AddBuilding(BuildingType.City, null, 0, 0);
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);

			Assert.IsTrue(IsOffered(_action, infantry, 1, 0));
			Assert.IsTrue(IsOffered(_action, infantry, 0, 0));
		}

		[TestMethod]
		public void IsOffered_NotOnItsOwnBuildingOrWithoutOne()
		{
			Board.AddBuilding(BuildingType.City, Red, 1, 0);
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);

			Assert.IsFalse(IsOffered(_action, infantry, 1, 0));
			Assert.IsFalse(IsOffered(_action, infantry, 0, 1));
		}

		[TestMethod]
		public void IsOffered_NotToAUnitThatCantCapture()
		{
			Board.AddBuilding(BuildingType.City, Blue, 1, 0);

			Assert.IsFalse(IsOffered(_action, Board.AddUnit("Tank", Red, 0, 0), 1, 0));
		}

		[TestMethod]
		public void IsOffered_NotWhileAnEnemyStandsThere()
		{
			Board.AddBuilding(BuildingType.City, Blue, 1, 0);
			Board.AddUnit("Infantry", Blue, 1, 0);

			Assert.IsFalse(IsOffered(_action, Board.AddUnit("Infantry", Red, 0, 0), 1, 0));
		}

		[TestMethod]
		public void Execute_MovesThereAndCaptures()
		{
			var city = Board.AddBuilding(BuildingType.City, null, 1, 0);
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);
			var session = Select(infantry);

			Assert.IsNull(Execute(_action, session, 1, 0));

			Assert.AreEqual(new Point(1, 0), infantry.Position);
			Assert.IsTrue(infantry.Moved);
			Assert.AreSame(Red, city.Player);
			AssertFinished(session);
		}
	}
}
