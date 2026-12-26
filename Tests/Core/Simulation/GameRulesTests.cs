using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core.Simulation
{
	/// <summary>Each rule of <see cref="GameRules"/>, on a board that breaks only that one.</summary>
	[TestClass]
	public class GameRulesTests
	{
		private Player _red;
		private Player _blue;
		private Board _board;
		private Unit _infantry;
		private Unit _copter;
		private Building _city;

		/// <summary>A valid board: each player has units and buildings, and red's copter can carry infantry.</summary>
		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1);
			_blue = new Player(2, 2);
			_board = new Board(9, 5, _red, _blue);
			_infantry = _board.AddUnit("Infantry", _red, 1, 1);
			_copter = _board.AddUnit("Transport Copter", _red, 2, 1);
			_board.AddUnit("Tank", _blue, 7, 3);
			_city = _board.AddBuilding(BuildingType.City, _red, 0, 0);
			_board.AddBuilding(BuildingType.City, _blue, 8, 4);
			_board.AddBuilding(BuildingType.City, null, 4, 4);
		}

		[TestMethod]
		public void AValidBoard_BreaksNothing()
		{
			Aboard(_copter, "Infantry");

			AssertBroken();
		}

		[TestMethod]
		public void AUnitOutsideTheMap()
		{
			_board.AddUnit("Infantry", _red, 9, 0);

			AssertBroken("Infantry of player 1 at (9, 0) is outside the map.");
		}

		[TestMethod]
		public void TwoUnitsOnOneTile()
		{
			_board.AddUnit("Tank", _blue, 1, 1);

			AssertBroken("Infantry of player 1 at (1, 1) and Tank of player 2 at (1, 1) are on the same tile.");
		}

		[TestMethod]
		[DataRow(0)]
		[DataRow(101)]
		public void ALifeOutOfRange(int life)
		{
			_infantry.Life = life;

			AssertBroken($"Infantry of player 1 at (1, 1) has {life} life.");
		}

		[TestMethod]
		public void NegativeGas_OnTheMapOrAboard()
		{
			SetGas(_infantry, -1);
			SetGas(Aboard(_copter, "Infantry"), -2);

			AssertBroken(
				"Infantry of player 1 at (1, 1) has -1 gas.",
				"Infantry of player 1 at (2, 1) has -2 gas.");
		}

		[TestMethod]
		public void AUnitMissingFromItsPlayer()
		{
			_red.Units.Remove(_infantry);

			AssertBroken("player 1's units have Infantry of player 1 at (1, 1) 0 times instead of 1.");
		}

		[TestMethod]
		public void AUnitNoLongerInPlay()
		{
			_board.Units.Remove(_infantry);

			AssertBroken("player 1's units have Infantry of player 1 at (1, 1) 1 times instead of 0.");
		}

		[TestMethod]
		public void AUnitAboardWithoutACarrier()
		{
			CargoOf(_copter).Add(_board.Catalog.Create("Infantry", _red, _copter.Position));

			AssertBroken("Infantry of player 1 at (2, 1) is aboard Transport Copter of player 1 at (2, 1), but its carrier is none.");
		}

		[TestMethod]
		public void AUnitAboardElsewhere()
		{
			Aboard(_copter, "Infantry").Move(new Point(3, 1), 0);

			AssertBroken("Infantry of player 1 at (3, 1) is aboard Transport Copter of player 1 at (2, 1), but not at its position.");
		}

		[TestMethod]
		public void AUnitOnTheMapAndAboard()
		{
			// The copter forgets its passenger, which is back on the map but still has a carrier.
			_board.Units.Add(Aboard(_copter, "Infantry"));
			CargoOf(_copter).Clear();
			_board.Units.Last().Move(new Point(3, 1), 0);

			AssertBroken("Infantry of player 1 at (3, 1) is on the map and aboard Transport Copter of player 1 at (2, 1).");
		}

		[TestMethod]
		public void ACarrierOverCapacity()
		{
			// Taken off while the others board, so the copter doesn't refuse them.
			var first = Aboard(_copter, "Infantry");
			CargoOf(_copter).Clear();
			while (_copter.FreeRoom > 0)
				Aboard(_copter, "Infantry");
			CargoOf(_copter).Add(first);

			AssertBroken("Transport Copter of player 1 at (2, 1) is over capacity by 1.");
		}

		[TestMethod]
		public void ABuildingItsOwnerDoesntHave()
		{
			_red.Buildings.Remove(_city);

			AssertBroken("player 1's buildings have City at (0, 0) 0 times instead of 1.");
		}

		[TestMethod]
		public void ABuildingItsOwnerHasTwice()
		{
			_red.Buildings.Add(_city);

			AssertBroken("player 1's buildings have City at (0, 0) 2 times instead of 1.");
		}

		[TestMethod]
		public void ABuildingAnotherPlayerHas()
		{
			_blue.Buildings.Add(_city);

			AssertBroken("player 2's buildings have City at (0, 0) 1 times instead of 0.");
		}

		[TestMethod]
		public void NegativeMoney()
		{
			_blue.Money = -1;

			AssertBroken("player 2 has -1 money.");
		}

		[TestMethod]
		public void ADefeatedPlayerStillInPlay()
		{
			_blue.Defeat("Lost");

			AssertBroken("player 2 is defeated, but has 1 units and 1 buildings.");
		}

		[TestMethod]
		public void AUnitMovedTooFar()
		{
			AssertBrokenAfter(() => _infantry.Move(new Point(5, 1), 0),
				"Infantry of player 1 at (5, 1) could not go there from (1, 1).");
		}

		[TestMethod]
		public void AUnitMovedFurtherThanItsGas()
		{
			SetGas(_infantry, 1);

			AssertBrokenAfter(() => _infantry.Move(new Point(1, 3), 0),
				"Infantry of player 1 at (1, 3) could not go there from (1, 1).");
		}

		[TestMethod]
		public void AUnitMovedAsFarAsItsGas_BreaksNothing()
		{
			SetGas(_infantry, 2);

			AssertBrokenAfter(() => _infantry.Move(new Point(1, 3), 2));
		}

		[TestMethod]
		public void AUnitMovedWhenItAlreadyHad()
		{
			_infantry.Moved = true;

			AssertBrokenAfter(() =>
				{
					_infantry.Moved = false;
					_infantry.Move(new Point(1, 2), 0);
				},
				"Infantry of player 1 at (1, 2) could not go there from (1, 1).");
		}

		[TestMethod]
		public void AnotherPlayersUnitMoved()
		{
			AssertBrokenAfter(() => _blue.Units.Single().Move(new Point(7, 2), 0),
				"Tank of player 2 at (7, 2) could not go there from (7, 3).");
		}

		[TestMethod]
		public void AUnitThatMovedTooFarAndWasDestroyed()
		{
			AssertBrokenAfter(() =>
				{
					_infantry.Move(new Point(5, 1), 0);
					_infantry.Die();
					_board.Units.Remove(_infantry);
				},
				"Infantry of player 1 at (5, 1) could not go there from (1, 1).");
		}

		[TestMethod]
		public void AUnitBoardedACarrierOutOfReach()
		{
			_copter.Move(new Point(6, 1), 0);

			AssertBrokenAfter(BoardTheCopter, "Infantry of player 1 at (6, 1) could not go there from (1, 1).");
		}

		[TestMethod]
		public void MovingInRangeOrBoarding_BreaksNothing()
		{
			AssertBrokenAfter(() => _infantry.Move(new Point(1, 4), 0));
			_infantry.Moved = false;
			_copter.Move(new Point(2, 4), 0);
			AssertBrokenAfter(BoardTheCopter);
		}

		[TestMethod]
		public void AnAIUnitsPath_FromTileToTile_BreaksNothing()
		{
			AssertBrokenPath(new Point(1, 2), new[] { new Point(1, 1), new Point(1, 2) });
			AssertBrokenPath(new Point(1, 2), new[] { new Point(1, 2) });
		}

		[TestMethod]
		public void AnAIUnitsPath_WithOtherEnds()
		{
			AssertBrokenPath(new Point(1, 3), new[] { new Point(1, 1), new Point(1, 2) },
				"Infantry of player 1 at (1, 3) went from (1, 1), but its path goes from (1, 1) to (1, 2).");
		}

		[TestMethod]
		public void AnAIUnitsPath_WithAGap()
		{
			AssertBrokenPath(new Point(1, 3), new[] { new Point(1, 1), new Point(1, 3) },
				"Infantry of player 1 at (1, 3) jumped from (1, 1) to (1, 3).");
		}

		[TestMethod]
		public void AnAIUnitsPath_ThroughAnEnemyOrTerrainItCantEnter()
		{
			_board.AddUnit("Tank", _blue, 1, 2);
			AssertBrokenPath(new Point(0, 2), new[] { new Point(1, 1), new Point(1, 2), new Point(0, 2) },
				"Infantry of player 1 at (0, 2) could not go through (1, 2).");

			_board.Set(1, 0, "Sea");
			AssertBrokenPath(new Point(1, 1), new[] { new Point(0, 2), new Point(0, 1), new Point(0, 0), new Point(1, 0), new Point(1, 1) },
				"Infantry of player 1 at (1, 1) could not go through (1, 0).");
		}

		/// <summary>Moves the infantry and checks what is wrong with the path it is said to have taken.</summary>
		private void AssertBrokenPath(Point destination, Point[] path, params string[] problems)
		{
			_infantry.Moved = false;
			var rules = new GameRules(new GameSession(_board.Players, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog, 1, 1));
			_infantry.Move(destination, 0);
			CollectionAssert.AreEqual(problems, rules.BrokenBy(new AIStep(_infantry, path)).ToArray());
		}

		private void BoardTheCopter()
		{
			_board.Units.Remove(_infantry);
			_infantry.Board(_copter);
		}

		private void AssertBroken(params string[] problems) => AssertBrokenAfter(() => { }, problems);

		private void AssertBrokenAfter(Action action, params string[] problems)
		{
			// Made without Board.Session, which would start the turn: income, and moved units ready again.
			var session = new GameSession(_board.Players, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog, 1, 1);
			var rules = new GameRules(session);
			action();
			CollectionAssert.AreEqual(problems, rules.Broken().ToArray());
		}

		/// <summary>A new unit aboard a carrier, still free to act.</summary>
		private Unit Aboard(Unit carrier, string type)
		{
			var unit = _board.Catalog.Create(type, carrier.Player, carrier.Position);
			unit.BoardAtStart(carrier);
			return unit;
		}

		private static void SetGas(Unit unit, int gas) => unit.Restore(unit.Life, unit.Ammo, gas, unit.Moved, unit.Defending);

		/// <summary>The list behind <see cref="Unit.Cargo"/>, to break it.</summary>
		private static List<Unit> CargoOf(Unit carrier) => (List<Unit>)carrier.Cargo;
	}
}
