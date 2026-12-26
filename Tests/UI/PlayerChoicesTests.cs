using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;
using TBS.Core.Localization;
using TBS.Core.Players;
using TBS.UI;

namespace TBS.Tests.UI
{
	/// <summary>Choosing who plays each player before a game starts (#178).</summary>
	[TestClass]
	public class PlayerChoicesTests
	{
		[TestMethod]
		public void Player1StartsAsAPerson_AndTheOthersAsTheComputer()
		{
			var choices = new PlayerChoices(3);

			CollectionAssert.AreEqual(new[] { true, false, false }, choices.People.ToArray());
			Assert.IsTrue(choices.HasPerson);
		}

		[TestMethod]
		public void EveryoneStartsOnNoTeam()
		{
			var choices = new PlayerChoices(3);

			CollectionAssert.AreEqual(new[] { Team.None, Team.None, Team.None }, choices.Teams.Teams.ToArray());
		}

		[TestMethod]
		public void TogglePerson_SwitchesBetweenAPersonAndTheComputer()
		{
			var choices = new PlayerChoices(2);

			choices.TogglePerson(1);
			CollectionAssert.AreEqual(new[] { true, true }, choices.People.ToArray());

			choices.TogglePerson(1);
			CollectionAssert.AreEqual(new[] { true, false }, choices.People.ToArray());
		}

		[TestMethod]
		public void HasPerson_IsFalse_WhenOnlyComputersPlay()
		{
			var choices = new PlayerChoices(2);

			choices.TogglePerson(0);

			Assert.IsFalse(choices.HasPerson);
		}

		[TestMethod]
		public void HasPerson_IsTrue_WhenAnotherPlayerIsThePerson()
		{
			var choices = new PlayerChoices(2);
			choices.TogglePerson(0);

			choices.TogglePerson(1);

			Assert.IsTrue(choices.HasPerson);
		}

		[TestMethod]
		public void Teams_NeedTwoSides_WhateverWhoPlays()
		{
			var choices = new PlayerChoices(3);
			choices.TogglePerson(1);
			for (var i = 0; i < 3; ++i)
				choices.Teams.Change(i, (int)Team.Eagles);

			Assert.IsFalse(choices.Teams.HasTwoSides);
		}

		[TestMethod]
		public void CreatePlayer_MakesAPerson_WithTheChosenTeam()
		{
			var choices = new PlayerChoices(3);
			choices.Teams.Change(0, (int)Team.Cobras);

			var player = choices.CreatePlayer(0, 4, DecisionFactory.CreateDefault());

			Assert.IsNotInstanceOfType<PlayerAI>(player);
			Assert.IsFalse(player.IsAI);
			Assert.AreEqual(1, player.Number);
			Assert.AreEqual(4, player.Version);
			Assert.AreEqual(Team.Cobras, player.Team);
		}

		[TestMethod]
		public void CreatePlayer_MakesAComputerPlayer_WithTheChosenTeam()
		{
			var choices = new PlayerChoices(3);
			choices.Teams.Change(2, (int)Team.Wolves);

			var player = choices.CreatePlayer(2, 3, DecisionFactory.CreateDefault());

			Assert.IsInstanceOfType<PlayerAI>(player);
			Assert.IsTrue(player.IsAI);
			Assert.AreEqual(3, player.Number);
			Assert.AreEqual(3, player.Version);
			Assert.AreEqual(Team.Wolves, player.Team);
			Assert.AreEqual(0, player.Money);
		}

		[TestMethod]
		public void CreatePlayer_MakesASecondPerson_WhenChosen()
		{
			var choices = new PlayerChoices(2);
			choices.TogglePerson(1);

			var player = choices.CreatePlayer(1, 2, DecisionFactory.CreateDefault());

			Assert.IsNotInstanceOfType<PlayerAI>(player);
			Assert.AreEqual(2, player.Number);
		}

		[TestMethod]
		[DataRow(2, false)]
		[DataRow(3, true)]
		public void TeamsAreOffered_WithMoreThanTwoPlayers(int players, bool offered)
		{
			Assert.AreEqual(offered, new PlayerChoices(players).TeamsAreOffered);
		}

		[TestMethod]
		public void Problem_IsNull_ByDefault()
		{
			Assert.IsNull(new PlayerChoices(3).Problem);
		}

		[TestMethod]
		public void Problem_SaysAPersonIsNeeded_WhenOnlyComputersPlay()
		{
			var choices = new PlayerChoices(3);
			choices.TogglePerson(0);

			Assert.AreEqual(Strings.GamePlayers_NoPerson, choices.Problem);
		}

		[TestMethod]
		public void Problem_SaysTwoSidesAreNeeded_WhenEveryoneIsOnOneTeam()
		{
			var choices = new PlayerChoices(3);
			for (var i = 0; i < 3; ++i)
				choices.Teams.Change(i, (int)Team.Bears);

			Assert.AreEqual(Strings.Teams_OneSide, choices.Problem);
		}

		[TestMethod]
		public void Line_WithTwoPlayers_SaysWhoPlays_WithoutATeam()
		{
			var choices = new PlayerChoices(2);

			Assert.AreEqual(string.Format(Strings.GamePlayers_Player, 1, "red", Strings.GamePlayers_Person), choices.Line(0, "red"));
			Assert.AreEqual(string.Format(Strings.GamePlayers_Player, 2, "blue", Strings.GamePlayers_Computer), choices.Line(1, "blue"));
		}

		[TestMethod]
		public void Line_WithMorePlayers_AlsoSaysTheTeam()
		{
			var choices = new PlayerChoices(3);
			choices.TogglePerson(2);
			choices.Teams.Change(2, (int)Team.Eagles);

			Assert.AreEqual(
				string.Format(Strings.GamePlayers_PlayerWithTeam, 3, "yellow", Strings.GamePlayers_Person, DisplayNames.Team(Team.Eagles)),
				choices.Line(2, "yellow"));
		}
	}
}
