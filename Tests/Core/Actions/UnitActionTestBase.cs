using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Session.Actions;
using TBS.Core.Units;

namespace TBS.Tests.Core.Actions
{
	/// <summary>A 9×9 board of plains for testing one unit action at a time, with red to play.</summary>
	public abstract class UnitActionTestBase
	{
		private protected Player Red { get; private set; }
		private protected Player Blue { get; private set; }
		private protected Board Board { get; private set; }

		[TestInitialize]
		public void SetUpBoard()
		{
			Red = new Player(1, 1);
			Blue = new Player(2, 2);
			Board = new Board(9, 9, Red, Blue);
			Board.AddUnit("Infantry", Blue, 8, 8);
		}

		/// <summary>A game with one of the board's units selected.</summary>
		private protected GameSession Select(Unit unit)
		{
			var session = Board.Session();
			session.Select(unit);
			return session;
		}

		/// <summary>Puts a unit aboard a carrier on the board, as it would be at the start of a turn.</summary>
		private protected Unit Aboard(string type, Unit carrier)
		{
			var unit = Board.AddUnit(type, carrier.Player, (int)carrier.Position.X, (int)carrier.Position.Y);
			Board.Units.Remove(unit);
			unit.BoardAtStart(carrier);
			return unit;
		}

		/// <summary>Whether an action is in the menu for a tile, with a unit selected.</summary>
		private protected bool IsOffered(IUnitAction action, Unit unit, int x, int y) =>
			action.IsOffered(new UnitActionContext(Select(unit), new Vector2(x, y)));

		/// <summary>Carries an action out from a menu opened on a tile.</summary>
		private protected static string Execute(IUnitAction action, GameSession session, int x, int y) =>
			action.Execute(new UnitActionContext(session, new Vector2(x, y)));

		/// <summary>Checks the session is ready for the next unit's orders.</summary>
		private protected static void AssertFinished(GameSession session)
		{
			Assert.IsNull(session.SelectedUnit);
			Assert.IsFalse(session.AvailableMoves.Cast<bool>().Any(m => m));
		}
	}
}
