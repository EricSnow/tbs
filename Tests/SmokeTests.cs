using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Players;

namespace TBS.Tests
{
	[TestClass]
	public class SmokeTests
	{
		[TestMethod]
		public void UnitDefinitionsLoad()
		{
			Assert.IsNotNull(TestData.Catalog().Create("Infantry", new Player(1, 1), Microsoft.Xna.Framework.Vector2.Zero));
		}
	}
}
