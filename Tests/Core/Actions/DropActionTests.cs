using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Session.Actions;

namespace TBS.Tests.Core.Actions
{
	[TestClass]
	public class DropActionTests : UnitActionTestBase
	{
		private readonly DropAction _action = new DropAction();

		[TestMethod]
		public void IsOffered_WithUnitsAboard_OnAFreeTileOrItsOwn()
		{
			Board.AddUnit("Infantry", Blue, 1, 1);
			var rig = Board.AddUnit("Rig", Red, 0, 0);
			Aboard("Infantry", rig);

			Assert.IsTrue(IsOffered(_action, rig, 2, 0));
			Assert.IsTrue(IsOffered(_action, rig, 0, 0));
			Assert.IsFalse(IsOffered(_action, rig, 1, 1), "an enemy");
		}

		[TestMethod]
		public void IsOffered_NotWithoutUnitsAboard()
		{
			Assert.IsFalse(IsOffered(_action, Board.AddUnit("Rig", Red, 0, 0), 2, 0));
		}

		[TestMethod]
		public void Execute_MovesThereAndPutsTheUnitsDown()
		{
			var rig = Board.AddUnit("Rig", Red, 0, 0);
			var infantry = Aboard("Infantry", rig);
			var session = Select(rig);

			Assert.IsNull(Execute(_action, session, 2, 2));

			Assert.AreEqual(new Point(2, 2), rig.Position);
			Assert.AreEqual(new Point(1, 1), infantry.Position);
			CollectionAssert.Contains(session.Units.ToList(), infantry);
			AssertFinished(session);
		}

		[TestMethod]
		public void Execute_WithNowhereToPutThem_SaysSoAndKeepsTheSelection()
		{
			for (var y = 0; y < 9; ++y)
				for (var x = 0; x < 9; ++x)
					Board.Set(x, y, "Sea");
			Board.Set(3, 3, "Beach");
			var lander = Board.AddUnit("Lander", Red, 3, 3);
			Aboard("Tank", lander);
			var session = Select(lander);

			Assert.AreEqual(Strings.Drop_NoRoom, Execute(_action, session, 3, 3));

			Assert.AreSame(lander, session.SelectedUnit);
			Assert.AreEqual(1, lander.Cargo.Count);
		}
	}
}
