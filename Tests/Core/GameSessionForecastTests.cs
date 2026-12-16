using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>The damage forecast for the tile under the cursor (#94).</summary>
	[TestClass]
	public class GameSessionForecastTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(9, 9, _red, _blue);
		}

		[TestMethod]
		[DataRow("Infantry", 3, DisplayName = "Moves next to the enemy first")]
		[DataRow("Infantry", 1, DisplayName = "Already next to the enemy")]
		[DataRow("Artillery", 2, DisplayName = "Fires from where it is")]
		public void ForecastAt_AnEnemyInReach_IsWhatTheAttackThenDoes(string type, int distance)
		{
			_board.Set(2, 0, "Wood"); // where the moving infantry attacks from
			var unit = _board.AddUnit(type, _red, 0, 0);
			var enemy = _board.AddUnit("Infantry", _blue, distance, 0);
			var tile = new Vector2(distance, 0);
			// No way round, so the path is along the top row.
			for (var x = 0; x < 9; ++x)
				_board.Set(x, 1, "Sea");
			_board.Set(1, 0, "Road").Set(0, 0, "Road");
			var session = _board.Session();
			session.Select(unit);
			session.UpdateMovePath(tile);

			var forecast = session.ForecastAt(tile);
			session.Execute(session.MenuForSelectedUnit(tile).Context, GameSession.ActionAttack, tile);

			Assert.IsTrue(forecast.HasValue);
			Assert.IsTrue(forecast.Value.Dealt > 0);
			Assert.AreEqual(100 - Math.Max(0, enemy.Life), forecast.Value.Dealt);
			Assert.AreEqual(100 - Math.Max(0, unit.Life), forecast.Value.Taken);
		}

		[TestMethod]
		public void ForecastAt_NothingToAttack_IsNull()
		{
			var unit = _board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 1, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
			var session = _board.Session();
			var enemy = new Vector2(1, 0);

			Assert.IsNull(session.ForecastAt(enemy), "no unit selected");

			session.Select(unit);
			Assert.IsNotNull(session.ForecastAt(enemy));
			Assert.IsNull(session.ForecastAt(new Vector2(0, 1)), "empty tile");
			Assert.IsNull(session.ForecastAt(Vector2.Zero), "itself");
			Assert.IsNull(session.ForecastAt(new Vector2(8, 8)), "out of reach");
			Assert.IsNull(session.ForecastAt(new Vector2(-1, -1)), "off the map");

			unit.Moved = true;
			Assert.IsNull(session.ForecastAt(enemy), "it has already moved");
		}
	}
}
