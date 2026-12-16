using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Session.Actions;
using TBS.Core.Session;

namespace TBS.Tests.Core.Actions
{
	[TestClass]
	public class UnitActionsTests : UnitActionTestBase
	{
		[TestMethod]
		public void All_HasEachUnitActionOnce()
		{
			CollectionAssert.AreEquivalent(
				new[]
				{
					GameSession.ActionMove, GameSession.ActionAttack, GameSession.ActionCapture, GameSession.ActionDefend,
					GameSession.ActionMoveDefend, GameSession.ActionMerge, GameSession.ActionBoard, GameSession.ActionDrop,
				},
				UnitActions.All.Select(a => a.Id).ToArray());
		}

		[TestMethod]
		public void OfferedIn_KeepsTheMenuOrder()
		{
			Board.AddBuilding(BuildingType.City, Blue, 1, 0);
			var recon = Board.AddUnit("Recon", Red, 0, 0);
			Aboard("Infantry", recon);

			CollectionAssert.AreEqual(
				new[] { GameSession.ActionCapture, GameSession.ActionMove, GameSession.ActionMoveDefend, GameSession.ActionDrop },
				UnitActions.OfferedIn(new UnitActionContext(Select(recon), new Point(1, 0))).ToArray());
		}

		[TestMethod]
		public void Find_ByItsId_OrNull()
		{
			foreach (var action in UnitActions.All)
				Assert.AreSame(action, UnitActions.Find(action.Id));
			Assert.IsNull(UnitActions.Find(GameSession.ActionCancel));
		}
	}
}
