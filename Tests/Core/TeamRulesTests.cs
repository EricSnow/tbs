using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core
{
	/// <summary>Who is on whose side, and what allies can't do to each other (#127). Red and blue are allies; green is alone.</summary>
	[TestClass]
	public class TeamRulesTests
	{
		private Player _red;
		private Player _blue;
		private Player _green;
		private Board _board;

		[TestInitialize]
		public void SetUp()
		{
			_red = new Player(1, 1) { Team = Team.Eagles };
			_blue = new Player(2, 2) { Team = Team.Eagles };
			_green = new Player(3, 3);
			_board = new Board(9, 9, _red, _blue, _green);
		}

		[TestMethod]
		public void ANewPlayer_HasNoTeam()
		{
			Assert.AreEqual(Team.None, new Player(1, 1).Team);
			Assert.AreEqual(Team.None, new PlayerAI(2, 2).Team);
		}

		[TestMethod]
		[DataRow(Team.Eagles, Team.Eagles, true)]
		[DataRow(Team.Eagles, Team.Cobras, false)]
		[DataRow(Team.Eagles, Team.None, false)]
		[DataRow(Team.None, Team.Eagles, false)]
		[DataRow(Team.None, Team.None, false, DisplayName = "No team: every player for themselves")]
		public void IsFriendOf_AnotherPlayer_OnlyOnTheSameTeam(Team team, Team otherTeam, bool friends)
		{
			var player = new Player(1, 1) { Team = team };

			Assert.AreEqual(friends, player.IsFriendOf(new Player(2, 2) { Team = otherTeam }));
		}

		[TestMethod]
		[DataRow(Team.None)]
		[DataRow(Team.Bears)]
		public void IsFriendOf_Themselves_ButNotNobody(Team team)
		{
			var player = new Player(1, 1) { Team = team };

			Assert.IsTrue(player.IsFriendOf(player));
			Assert.IsFalse(player.IsFriendOf(null), "the owner of a neutral building");
		}

		// ---- Attacking ----

		[TestMethod]
		[DataRow("Tank", 1)]
		[DataRow("Artillery", 2)]
		public void AnAllysUnit_CantBeAttacked(string type, int distance)
		{
			var unit = _board.AddUnit(type, _red, 0, 0);
			_board.AddUnit("Infantry", _blue, distance, 0);
			var session = Select(unit);

			Assert.AreEqual(1, session.AvailableAttacks[0, distance], "in range, but not a target");
			Assert.IsNull(session.MenuForSelectedUnit(new Point(distance, 0)));
			Assert.IsNull(session.ForecastAt(new Point(distance, 0)));
		}

		[TestMethod]
		public void AnEnemysUnit_CanStillBeAttacked()
		{
			var tank = _board.AddUnit("Tank", _red, 0, 0);
			_board.AddUnit("Infantry", _green, 1, 0);

			CollectionAssert.Contains(Select(tank).MenuForSelectedUnit(new Point(1, 0)).Actions.ToList(), GameSession.ActionAttack);
		}

		// ---- What stays separate ----

		[TestMethod]
		[DataRow("Rig", DisplayName = "Boarding")]
		[DataRow("Infantry", DisplayName = "Merging")]
		public void AnAllysUnit_OffersNeitherBoardingNorMerging(string allyType)
		{
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);
			_board.AddUnit(allyType, _blue, 1, 0).Life = 50;

			Assert.IsNull(Select(infantry).MenuForSelectedUnit(new Point(1, 0)));
		}

		// ---- Capturing ----

		[TestMethod]
		public void AnAllysBuilding_CantBeCaptured()
		{
			var city = _board.AddBuilding(BuildingType.City, _blue, 1, 0);
			var infantry = _board.AddUnit("Infantry", _red, 0, 0);

			var menu = Select(infantry).MenuForSelectedUnit(new Point(1, 0));
			infantry.Capture(city);

			CollectionAssert.DoesNotContain(menu.Actions.ToList(), GameSession.ActionCapture);
			CollectionAssert.Contains(menu.Actions.ToList(), GameSession.ActionMove, "it can still stand there");
			Assert.AreSame(_blue, city.Player);
			Assert.IsFalse(city.Neutralized);
		}

		[TestMethod]
		public void CanBeCapturedBy_EnemyAndNeutralBuildings_ButNotTheSides()
		{
			Assert.IsTrue(_board.AddBuilding(BuildingType.City, _green, 0, 0).CanBeCapturedBy(_red));
			Assert.IsTrue(_board.AddBuilding(BuildingType.City, null, 1, 0).CanBeCapturedBy(_red));
			Assert.IsTrue(_board.AddBuilding(BuildingType.Headquarter, null, 2, 0).CanBeCapturedBy(_red), "nobody's headquarters");
			Assert.IsFalse(_board.AddBuilding(BuildingType.City, _red, 3, 0).CanBeCapturedBy(_red));
			Assert.IsFalse(_board.AddBuilding(BuildingType.City, _blue, 4, 0).CanBeCapturedBy(_red));
		}

		[TestMethod]
		public void AnAllysNeutralHeadquarters_CanOnlyBeWonBackByTheAlly()
		{
			var hq = _board.AddBuilding(BuildingType.Headquarter, _blue, 0, 0);
			hq.Capture(_board.AddUnit("Infantry", _green, 0, 0));
			Assert.IsNull(hq.Player);

			hq.Capture(_board.AddUnit("Infantry", _red, 1, 0));

			Assert.IsNull(hq.Player, "taking it would defeat the ally");
			Assert.IsFalse(_blue.Defeated);
			Assert.IsTrue(hq.CanBeCapturedBy(_blue));
			Assert.IsTrue(hq.CanBeCapturedBy(_green));
		}

		[TestMethod]
		public void TheHeadquartersOfAnAllyWhoIsOut_CanBeCaptured()
		{
			var hq = _board.AddBuilding(BuildingType.Headquarter, _blue, 0, 0);
			_blue.Defeat("no units left");
			hq.Player = null;

			Assert.IsTrue(hq.CanBeCapturedBy(_red), "neutral");

			hq.Player = _green;
			Assert.IsTrue(hq.CanBeCapturedBy(_red), "taken by an enemy");
		}

		private GameSession Select(Unit unit)
		{
			var session = _board.Session();
			session.Select(unit);
			return session;
		}
	}
}
