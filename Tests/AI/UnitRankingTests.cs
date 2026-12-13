using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	[TestClass]
	public class UnitRankingTests
	{
		private static UnitOption Unit(string type, int price, double attack) =>
			new UnitOption(type, UnitCategory.Land, price, "Factory") { Attack = attack };

		[TestMethod]
		public void Best_TheMostExpensive_ThenTheHardestHitter()
		{
			var cheap = Unit("A", 1000, 99);
			var dear = Unit("B", 2000, 1);
			var dearStrong = Unit("C", 2000, 50);

			Assert.AreSame(dearStrong, UnitRanking.Best(new[] { cheap, dear, dearStrong }));
			Assert.IsNull(UnitRanking.Best(new UnitOption[0]));
		}

		[TestMethod]
		public void Cheapest_TheCheapest_ThenTheHardestHitter()
		{
			var cheapWeak = Unit("A", 1000, 1);
			var cheapStrong = Unit("B", 1000, 50);
			var dear = Unit("C", 2000, 99);

			Assert.AreSame(cheapStrong, UnitRanking.Cheapest(new[] { dear, cheapWeak, cheapStrong }));
			Assert.IsNull(UnitRanking.Cheapest(new UnitOption[0]));
		}

		[TestMethod]
		public void Cheapest_FullTieBreaks()
		{
			var slow = new UnitOption("Z", UnitCategory.Land, 1000, "Factory") { Attack = 5, Toughness = 2, Movement = 3 };
			var fast = slow with { Type = "Y", Movement = 6 };
			var tough = slow with { Type = "X", Toughness = 3 };
			var a = slow with { Type = "A" };

			Assert.AreSame(tough, UnitRanking.Cheapest(new[] { slow, fast, tough }));
			Assert.AreSame(fast, UnitRanking.Cheapest(new[] { slow, fast }));
			Assert.AreSame(a, UnitRanking.Cheapest(new[] { slow, a }));
		}
	}
}
