using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// With fog of war (#185), what the game tells a human player about their unit's range,
	/// path, menu and forecast is the same as if a hidden enemy weren't there.
	/// </summary>
	[TestClass]
	public class GameSessionFogTests
	{
		private static readonly Point Hidden = new Point(4, 1);

		/// <summary>
		/// A red Tank at (1, 1) and a wood at (4, 1), within its vision but two tiles away,
		/// with a blue Infantry hiding in it if <paramref name="withEnemy"/>.
		/// </summary>
		private static (Board Board, Unit Tank) Scene(bool withEnemy)
		{
			var red = new Player(1, 1);
			var blue = new Player(2, 2);
			var board = new Board(10, 3, red, blue);
			board.Set(Hidden.X, Hidden.Y, "Wood");
			var tank = board.AddUnit("Tank", red, 1, 1);
			if (withEnemy)
				board.AddUnit("Infantry", blue, Hidden.X, Hidden.Y);
			return (board, tank);
		}

		private static GameSession Foggy(Board board) =>
			new GameSession(board.Players, board.Terrains, board.Buildings, board.Units, board.Catalog) { IsFoggy = true };

		[TestMethod]
		public void ComputeMoves_AreAsIfAHiddenEnemyWerentThere()
		{
			var (empty, emptyTank) = Scene(false);
			var (board, tank) = Scene(true);

			var moves = Foggy(board).ComputeMoves(tank);

			CollectionAssert.AreEqual(empty.Session().ComputeMoves(emptyTank), moves);
			Assert.IsTrue(moves[Hidden.Y, Hidden.X], "the hidden enemy's tile looks free");
			Assert.IsFalse(board.Session().ComputeMoves(tank)[Hidden.Y, Hidden.X], "without fog, it isn't");
		}

		[TestMethod]
		[DataRow(true, DisplayName = "the unit's options")]
		[DataRow(false, DisplayName = "the previews")]
		public void ComputeAttacks_AreAsIfAHiddenEnemyWerentThere(bool real)
		{
			var (empty, emptyTank) = Scene(false);
			var (board, tank) = Scene(true);

			var attacks = Foggy(board).ComputeAttacks(tank, real);

			CollectionAssert.AreEqual(empty.Session().ComputeAttacks(emptyTank, real), attacks);
			Assert.AreEqual(2, board.Session().ComputeAttacks(tank, real)[Hidden.Y, Hidden.X], "without fog, the enemy is a target");
		}

		[TestMethod]
		public void ComputeAttacks_StillMarkASeenEnemy()
		{
			var (board, tank) = Scene(false);
			board.AddUnit("Infantry", board.Players[1], 3, 0);

			Assert.AreEqual(2, Foggy(board).ComputeAttacks(tank)[0, 3]);
		}

		[TestMethod]
		public void MenuForSelectedUnit_OnAHiddenEnemy_IsAMove()
		{
			var (board, tank) = Scene(true);
			var foggy = Foggy(board);
			var clear = board.Session();
			foggy.Select(tank);
			clear.Select(tank);

			Assert.AreEqual(GameSession.ContextMove, foggy.MenuForSelectedUnit(Hidden).Context);
			Assert.AreEqual(GameSession.ContextDirectAttack, clear.MenuForSelectedUnit(Hidden).Context, "without fog");
		}

		[TestMethod]
		public void ForecastAt_AHiddenEnemy_IsNull()
		{
			var (board, tank) = Scene(true);
			var foggy = Foggy(board);
			var clear = board.Session();
			foggy.Select(tank);
			clear.Select(tank);
			foggy.UpdateMovePath(Hidden);
			clear.UpdateMovePath(Hidden);

			Assert.IsNull(foggy.ForecastAt(Hidden));
			Assert.IsNotNull(clear.ForecastAt(Hidden), "without fog");
		}

		[TestMethod]
		[DataRow(4, 1, DisplayName = "onto the hidden enemy")]
		[DataRow(6, 1, DisplayName = "past it")]
		public void MovePathAndPathFor_AreAsIfAHiddenEnemyWerentThere(int x, int y)
		{
			var target = new Point(x, y);
			var (empty, emptyTank) = Scene(false);
			var (board, tank) = Scene(true);
			var expected = empty.Session();
			var foggy = Foggy(board);
			expected.Select(emptyTank);
			foggy.Select(tank);

			expected.UpdateMovePath(target);
			foggy.UpdateMovePath(target);

			CollectionAssert.AreEqual(expected.MovePath, foggy.MovePath, "the previewed path");
			CollectionAssert.AreEqual(
				expected.PathFor(expected.MenuForSelectedUnit(target), target).ToList(),
				foggy.PathFor(foggy.MenuForSelectedUnit(target), target).ToList(),
				"the route it would take");
		}

		[TestMethod]
		public void MenuForTile_OwnBaseWithAHiddenEnemyOnIt_OffersToBuild()
		{
			var (board, _) = Scene(false);
			board.AddBuilding(BuildingType.Factory, board.Players[0], 8, 1);
			board.Set(8, 1, "Wood");
			board.AddUnit("Infantry", board.Players[1], 8, 1);

			Assert.AreEqual(GameSession.ContextBuild, Foggy(board).MenuForTile(new Point(8, 1)).Context);
			Assert.AreEqual(GameSession.ContextEndTurn, board.Session().MenuForTile(new Point(8, 1)).Context, "without fog");
		}

		[TestMethod]
		public void VisibleUnitAt_HidesWhatTheViewerDoesntSee_OnlyWithFog()
		{
			var (board, tank) = Scene(true);
			var hidden = board.Units.Last();
			var foggy = Foggy(board);

			Assert.IsNull(foggy.VisibleUnitAt(Hidden));
			Assert.AreSame(tank, foggy.VisibleUnitAt(tank.Position));
			Assert.AreSame(hidden, board.Session().VisibleUnitAt(Hidden), "without fog");
		}

		[TestMethod]
		public void Viewer_IsTheCurrentHumanPlayer()
		{
			var (board, _) = Scene(true);

			Assert.AreSame(board.Players[0], Foggy(board).Viewer);
		}

		[TestMethod]
		public void Viewer_DuringAnAIsTurn_IsTheLastHumanBeforeIt()
		{
			var red = new Player(1, 1);
			var green = new Player(2, 2);
			var blue = new PlayerAI(3, 3);
			var board = new Board(10, 3, red, green, blue);
			board.AddUnit("Infantry", red, 0, 0);
			board.AddUnit("Infantry", green, 9, 0);
			board.AddUnit("Infantry", blue, 9, 2);
			var session = Foggy(board);

			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);
			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);

			Assert.IsTrue(session.IsAITurn);
			Assert.AreSame(green, session.Viewer);
		}

		[TestMethod]
		public void Viewer_WhenTheAIPlaysFirst_IsTheLastHumanInTurnOrder()
		{
			var blue = new PlayerAI(1, 1);
			var red = new Player(2, 2);
			var board = new Board(10, 3, blue, red);

			Assert.AreSame(red, Foggy(board).Viewer);
		}

		[TestMethod]
		public void Viewer_IsNobody_WithoutHumans_AndThenEveryUnitIsVisible()
		{
			var board = new Board(10, 3, new PlayerAI(1, 1), new PlayerAI(2, 2));
			board.Set(Hidden.X, Hidden.Y, "Wood");
			var hidden = board.AddUnit("Infantry", board.Players[1], Hidden.X, Hidden.Y);
			var session = Foggy(board);

			Assert.IsNull(session.Viewer);
			Assert.AreSame(hidden, session.VisibleUnitAt(Hidden));
		}

		[TestMethod]
		public void SeenBattlefield_DuringAnAIsTurn_HasEveryUnit()
		{
			var blue = new PlayerAI(1, 1);
			var red = new Player(2, 2);
			var board = new Board(10, 3, blue, red);
			board.Set(Hidden.X, Hidden.Y, "Wood");
			board.AddUnit("Tank", red, 1, 1);
			var hidden = board.AddUnit("Infantry", blue, Hidden.X, Hidden.Y);
			var session = Foggy(board);

			Assert.IsTrue(session.IsAITurn);
			Assert.AreSame(hidden, session.SeenBattlefield.UnitAt(Hidden), "the AI sees everything");
			Assert.IsNull(session.VisibleUnitAt(Hidden), "but the human looking on doesn't");
		}
	}
}
