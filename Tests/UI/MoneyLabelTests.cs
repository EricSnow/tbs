using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Players;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class MoneyLabelTests
	{
		[TestMethod]
		[DataRow(Team.None, "Player 2: 5000 €")]
		[DataRow(Team.Eagles, "Player 2 (Eagles): 5000 €")]
		public void For_NamesTheTeam_WhenThereIsOne(Team team, string expected)
		{
			Assert.AreEqual(expected, MoneyLabel.For(new Player(2, 3, 5000) { Team = team }));
		}
	}
}
