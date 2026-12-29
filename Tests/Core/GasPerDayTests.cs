using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>
	/// Aircraft use gas every day (#151): planes 5, copters 2, at the start of their player's
	/// turn from day 2. A plane on the map with no gas left crashes; other units are stranded.
	/// </summary>
	[TestClass]
	public class GasPerDayTests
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
			// So that no player is out of the game when they lose their aircraft.
			_board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit("Infantry", _blue, 8, 8);
		}

		private Unit Add(string type, Player player, int x, int y, int gas)
		{
			var unit = _board.AddUnit(type, player, x, y);
			unit.Restore(unit.Life, unit.Ammo, gas, false, false);
			return unit;
		}

		private static void EndTurns(GameSession session, int count)
		{
			for (var i = 0; i < count; ++i)
				session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);
		}

		/// <summary>Plays on to red's turn on day 2, the first that uses daily gas.</summary>
		private GameSession RedsSecondDay()
		{
			var session = _board.Session();
			EndTurns(session, 2);
			Assert.AreEqual(2, session.Turn);
			Assert.AreEqual(1, session.CurrentPlayerNumber);
			return session;
		}

		// ----- Daily gas

		[TestMethod]
		[DataRow("Fighter", 94, DisplayName = "A plane: 5")]
		[DataRow("Battle Copter", 97, DisplayName = "A copter: 2")]
		[DataRow("Tank", 70, DisplayName = "A land unit: none")]
		[DataRow("Cruise Missile", 99, DisplayName = "The Cruise Missile: none")]
		public void EachDay_AUnitUsesItsDailyGas(string type, int gasLeft)
		{
			var unit = _board.AddUnit(type, _red, 4, 4);

			RedsSecondDay();

			Assert.AreEqual(gasLeft, unit.Gas);
		}

		[TestMethod]
		public void OnDay1_NoDailyGasIsUsed_EvenByTheSecondPlayer()
		{
			var fighter = _board.AddUnit("Fighter", _blue, 4, 4);
			var session = _board.Session();

			EndTurns(session, 1);
			Assert.AreEqual(2, session.CurrentPlayerNumber);
			Assert.AreEqual(99, fighter.Gas, "blue's turn on day 1");

			EndTurns(session, 2);
			Assert.AreEqual(94, fighter.Gas, "blue's turn on day 2");
		}

		[TestMethod]
		public void OnlyTheCurrentPlayersUnits_UseDailyGas()
		{
			var blues = _board.AddUnit("Fighter", _blue, 4, 4);

			RedsSecondDay();

			Assert.AreEqual(99, blues.Gas, "blue's day 2 hasn't started");
		}

		[TestMethod]
		public void DailyGas_StopsAtNone()
		{
			var copter = Add("Battle Copter", _red, 4, 4, 1);

			RedsSecondDay();

			Assert.AreEqual(0, copter.Gas);
		}

		// ----- Crashing and stranding

		[TestMethod]
		public void APlaneWithNoGasLeft_Crashes()
		{
			var fighter = Add("Fighter", _red, 4, 4, 5);

			var session = RedsSecondDay();

			CollectionAssert.DoesNotContain(session.Units.ToList(), fighter);
			CollectionAssert.DoesNotContain(_red.Units, fighter);
		}

		[TestMethod]
		public void APlaneWithGasLeft_DoesntCrash()
		{
			var fighter = Add("Fighter", _red, 4, 4, 6);

			var session = RedsSecondDay();

			Assert.AreEqual(1, fighter.Gas);
			CollectionAssert.Contains(session.Units.ToList(), fighter);
		}

		[TestMethod]
		public void ACopterWithNoGasLeft_IsStranded_WithItsCargo()
		{
			var copter = Add("Transport Copter", _red, 4, 4, 2);
			var infantry = _board.AddUnit("Infantry", _red, 4, 4);
			_board.Units.Remove(infantry);
			infantry.Board(copter);

			var session = RedsSecondDay();

			CollectionAssert.Contains(session.Units.ToList(), copter);
			CollectionAssert.Contains(copter.Cargo.ToList(), infantry);
			session.Select(copter);
			Assert.IsFalse(session.AvailableMoves[4, 5], "it can't move");
		}

		[TestMethod]
		public void APlaneAboardACarrier_UsesNoDailyGas_AndDoesntCrash()
		{
			_board.Set(4, 4, "Sea");
			var carrier = _board.AddUnit("Carrier", _red, 4, 4);
			var seaplane = Add("Seaplane", _red, 4, 4, 0);
			_board.Units.Remove(seaplane);
			seaplane.Board(carrier);

			RedsSecondDay();

			CollectionAssert.Contains(carrier.Cargo.ToList(), seaplane);
			CollectionAssert.Contains(_red.Units, seaplane);
			Assert.AreEqual(seaplane.Definition.Gas, seaplane.Gas, "the carrier refuels it");
		}

		[TestMethod]
		public void APlayerWhoseLastUnitCrashes_IsOut_AndTheGameGoesOn()
		{
			var (red, blue, green) = (new Player(1, 1), new Player(2, 2), new Player(3, 3));
			var board = new Board(9, 9, red, blue, green);
			var fighter = board.AddUnit("Fighter", red, 4, 4);
			fighter.Restore(fighter.Life, fighter.Ammo, 5, false, false);
			board.AddUnit("Infantry", blue, 0, 0);
			board.AddUnit("Infantry", green, 8, 8);
			var session = board.Session();

			EndTurns(session, 3);

			Assert.IsTrue(red.Defeated);
			Assert.IsFalse(session.IsGameOver);
			Assert.AreEqual(2, session.CurrentPlayerNumber, "red's turn is skipped");
			Assert.AreEqual(2, session.Turn);
		}

		[TestMethod]
		public void APlayerWhoseLastUnitCrashes_LosesATwoPlayerGame()
		{
			var (red, blue) = (new Player(1, 1), new Player(2, 2));
			var board = new Board(9, 9, red, blue);
			var fighter = board.AddUnit("Fighter", red, 4, 4);
			fighter.Restore(fighter.Life, fighter.Ammo, 5, false, false);
			board.AddUnit("Infantry", blue, 0, 0);
			var session = board.Session();

			EndTurns(session, 2);

			Assert.IsTrue(session.IsGameOver);
			Assert.IsTrue(red.Defeated);
			Assert.IsFalse(blue.Defeated);
		}

		// ----- Refuelling comes first

		[TestMethod]
		public void APlaneOnAnOwnAirport_IsRefuelled_NotCrashed()
		{
			_board.AddBuilding(BuildingType.Airport, _red, 4, 4);
			var fighter = Add("Fighter", _red, 4, 4, 5);

			var session = RedsSecondDay();

			CollectionAssert.Contains(session.Units.ToList(), fighter);
			Assert.AreEqual(99, fighter.Gas);
		}

		[TestMethod]
		public void ASeaplaneOnAnOwnAirport_IsRefuelled_NotCrashed()
		{
			_board.AddBuilding(BuildingType.Airport, _red, 4, 4);
			var seaplane = Add("Seaplane", _red, 4, 4, 5);

			var session = RedsSecondDay();

			CollectionAssert.Contains(session.Units.ToList(), seaplane);
			Assert.AreEqual(40, seaplane.Gas);
		}

		[TestMethod]
		public void ASeaplane_IsServicedOnlyByItsPlayersAirports()
		{
			var seaplane = _board.AddUnit("Seaplane", _red, 4, 4);

			Assert.IsTrue(seaplane.IsServicedBy(new Building(BuildingType.Airport, _red, new Point(4, 4))));
			Assert.IsFalse(seaplane.IsServicedBy(new Building(BuildingType.Airport, _blue, new Point(4, 4))));
			Assert.IsFalse(seaplane.IsServicedBy(new Building(BuildingType.Port, _red, new Point(4, 4))));
			Assert.IsFalse(seaplane.IsServicedBy(new Building(BuildingType.City, _red, new Point(4, 4))));
		}

		[TestMethod]
		public void AUnitNoBuildingMakes_OtherThanAPlane_IsServicedNowhere()
		{
			var catalog = TestData.CatalogWith(WithoutBuilding("Infantry"));
			var infantry = catalog.Create("Infantry", _red, new Point(4, 4));

			foreach (var type in new[] { BuildingType.Airport, BuildingType.Port, BuildingType.City, BuildingType.Factory })
				Assert.IsFalse(infantry.IsServicedBy(new Building(type, _red, new Point(4, 4))), type.ToString());
		}

		private static JsonObject WithoutBuilding(string type)
		{
			var units = TestData.UnitsJson();
			units[type]["building"] = null;
			return units;
		}

		[TestMethod]
		[DataRow(true, DisplayName = "The Rig first in the list")]
		[DataRow(false, DisplayName = "The plane first in the list")]
		public void APlaneNextToAnOwnRig_IsRefuelled_NotCrashed(bool rigFirst)
		{
			Unit fighter = null;
			if (!rigFirst)
				fighter = Add("Fighter", _red, 4, 4, 5);
			_board.AddUnit("Rig", _red, 4, 5);
			if (rigFirst)
				fighter = Add("Fighter", _red, 4, 4, 5);

			var session = RedsSecondDay();

			CollectionAssert.Contains(session.Units.ToList(), fighter);
			Assert.AreEqual(99, fighter.Gas);
		}

		[TestMethod]
		[DataRow("Transport Copter", DisplayName = "A stranded copter")]
		[DataRow("Tank", DisplayName = "A stranded tank")]
		public void AStrandedUnitNextToAnOwnRig_IsRefuelled(string type)
		{
			var unit = Add(type, _red, 4, 4, 0);
			_board.AddUnit("Rig", _red, 4, 5);

			RedsSecondDay();

			Assert.AreEqual(unit.Definition.Gas, unit.Gas);
		}
	}
}
