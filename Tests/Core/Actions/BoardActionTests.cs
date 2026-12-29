using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Localization;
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

		[TestMethod]
		public void Execute_PutsTheUnitAboard()
		{
			var rig = Board.AddUnit("Rig", Red, 1, 0);
			var infantry = Board.AddUnit("Infantry", Red, 0, 0);
			var session = Select(infantry);

			Assert.IsNull(Execute(_action, session, 1, 0));

			CollectionAssert.AreEqual(new[] { infantry }, rig.Cargo.ToArray());
			CollectionAssert.DoesNotContain(session.Units.ToList(), infantry);
			AssertFinished(session);
		}

		[TestMethod]
		public void Execute_WithUnitsAboard_SaysWhyNotAndKeepsTheSelection()
		{
			Board.AddUnit("Lander", Red, 1, 0);
			var recon = Board.AddUnit("Recon", Red, 0, 0);
			Aboard("Infantry", recon);
			var session = Select(recon);

			Assert.AreEqual(Strings.Board_NotEmpty, Execute(_action, session, 1, 0));

			Assert.AreSame(recon, session.SelectedUnit);
			Assert.IsFalse(recon.Moved);
		}
	}
}
