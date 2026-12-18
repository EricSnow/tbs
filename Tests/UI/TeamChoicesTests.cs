using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Players;
using TBS.UI;

namespace TBS.Tests.UI
{
	/// <summary>Choosing teams before a game starts (#127).</summary>
	[TestClass]
	public class TeamChoicesTests
	{
		[TestMethod]
		[DataRow(1, false)]
		[DataRow(2, false)]
		[DataRow(3, true)]
		[DataRow(4, true)]
		public void TeamsAreOffered_WithMoreThanTwoPlayers(int players, bool offered)
		{
			Assert.AreEqual(offered, TeamChoices.AreOffered(players));
		}

		[TestMethod]
		public void EveryoneStartsOnNoTeam()
		{
			var choices = new TeamChoices(3);

			CollectionAssert.AreEqual(new[] { Team.None, Team.None, Team.None }, choices.Teams.ToArray());
		}

		[TestMethod]
		public void Change_GoesThroughEveryTeam_AndRoundAgain()
		{
			var choices = new TeamChoices(3);

			foreach (var team in new[] { Team.Eagles, Team.Cobras, Team.Wolves, Team.Bears, Team.None })
			{
				choices.Change(1, 1);
				Assert.AreEqual(team, choices.Teams[1]);
			}
			choices.Change(1, -1);

			CollectionAssert.AreEqual(new[] { Team.None, Team.Bears, Team.None }, choices.Teams.ToArray());
		}

		[TestMethod]
		[DataRow(true, Team.None, Team.None, Team.None, DisplayName = "Everyone for themselves")]
		[DataRow(true, Team.Eagles, Team.Eagles, Team.None, DisplayName = "A team against one player")]
		[DataRow(true, Team.None, Team.Eagles, Team.Eagles, DisplayName = "One player against a team")]
		[DataRow(true, Team.Eagles, Team.Eagles, Team.Bears, DisplayName = "Two teams")]
		[DataRow(false, Team.Eagles, Team.Eagles, Team.Eagles, DisplayName = "Everyone on one team")]
		public void HasTwoSides_UnlessEveryoneIsOnOneTeam(bool expected, Team first, Team second, Team third)
		{
			var choices = new TeamChoices(3);
			choices.Change(0, (int)first);
			choices.Change(1, (int)second);
			choices.Change(2, (int)third);

			Assert.AreEqual(expected, choices.HasTwoSides);
		}
	}
}
