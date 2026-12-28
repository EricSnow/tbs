using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Session;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class ContextMenuLabelsTests
	{
		[TestMethod]
		public void ForActions_AreTheirNames()
		{
			var menu = new ContextMenuRequest(GameSession.ContextMove,
				new[] { GameSession.ActionMove, GameSession.ActionMoveDefend, GameSession.ActionCancel });

			CollectionAssert.AreEqual(new[] { "Move", "Move and defend", "Cancel" }, ContextMenuLabels.For(menu, 3).ToArray());
		}

		[TestMethod]
		public void ForABuildMenu_AreTheUnitsWithTheirPrices_ThenCancel()
		{
			var menu = new ContextMenuRequest(GameSession.ContextBuild,
				new[] { "Infantry", "Tank", GameSession.ActionCancel },
				new Dictionary<string, int> { ["Infantry"] = 1500, ["Tank"] = 7000 });

			CollectionAssert.AreEqual(new[] { "Infantry - 1500 €", "Tank - 7000 €", "Cancel" }, ContextMenuLabels.For(menu, 3).ToArray());
		}

		[TestMethod]
		public void EndTurn_SaysHowManyUnitsAreReady_WhenAnyAre()
		{
			var menu = new ContextMenuRequest(GameSession.ContextEndTurn, new[] { GameSession.ActionEndTurn });

			Assert.AreEqual("End turn", ContextMenuLabels.For(menu, 0).Single());
			Assert.AreEqual("End turn (1 unit ready)", ContextMenuLabels.For(menu, 1).Single());
			Assert.AreEqual("End turn (3 units ready)", ContextMenuLabels.For(menu, 3).Single());
		}
	}
}
