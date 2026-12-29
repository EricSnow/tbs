using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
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
		[DataRow("Infantry", DisplayName = "Moves and attacks")]
		[DataRow("Anti-Tank", DisplayName = "Attacks from where it is")]
		public void IsOffered_NotOnItsOwnTile(string type)
		{
			Board.AddUnit("Infantry", Blue, 1, 0);

			Assert.IsFalse(IsOffered(_action, Board.AddUnit(type, Red, 0, 0), 0, 0), "an enemy is in range, but the player clicks it to attack (#112)");
		}

		[TestMethod]
		public void IsOffered_OnItsOwnTile_NotWhereItCanCapture()
		{
			Board.AddUnit("Infantry", Blue, 1, 0);
			Board.AddBuilding(BuildingType.City, Blue, 0, 0);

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

		[TestMethod]
		public void Execute_FromADirectAttackMenu_FollowsThePathNextToTheEnemy()
		{
			var enemy = Board.AddUnit("Infantry", Blue, 3, 0);
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);
			var session = Select(infantry);
			session.UpdateMovePath(new Point(3, 0));

			Assert.IsNull(Execute(_action, session, 3, 0));

			Assert.AreEqual(new Point(2, 0), infantry.Position);
			Assert.IsTrue(infantry.Moved);
			Assert.IsTrue(enemy.Life < 100);
			AssertFinished(session);
		}

		[TestMethod]
		public void Execute_AgainstAnAdjacentEnemy_StaysWhereItIs()
		{
			var enemy = Board.AddUnit("Infantry", Blue, 1, 0);
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);
			var session = Select(infantry);

			Execute(_action, session, 1, 0);

			Assert.AreEqual(Point.Zero, infantry.Position);
			Assert.IsTrue(infantry.Moved);
			Assert.IsTrue(enemy.Life < 100);
		}

		[TestMethod]
		public void Execute_TakesDestroyedUnitsOffTheMap()
		{
			var enemy = Board.AddUnit("Infantry", Blue, 2, 0);
			enemy.Life = 1;
			var session = Select(Board.AddUnit("Artillery", Red, 0, 0));

			Execute(_action, session, 2, 0);

			CollectionAssert.DoesNotContain(session.Units.ToList(), enemy);
		}
	}
}
