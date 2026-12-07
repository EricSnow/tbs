using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Tests
{
	[TestClass]
	public class SmokeTests
	{
		[TestMethod]
		public void UnitDefinitionsLoad()
		{
			Assert.IsNotNull(UnitCreator.Unit("Infantry", new Player(1, 1), Microsoft.Xna.Framework.Vector2.Zero));
		}
	}
}
