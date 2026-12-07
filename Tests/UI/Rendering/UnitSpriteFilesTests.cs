using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Units;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class UnitSpriteFilesTests
	{
		[TestMethod]
		public void EveryUnitInUnitsXml_HasASprite()
		{
			CollectionAssert.AreEquivalent(TestData.UnitTypes().ToList(), UnitSpriteFiles.Names.Keys.ToList());
		}

		[TestMethod]
		public void UnitCreator_KnowsTheUnitTypes()
		{
			Assert.IsTrue(UnitCreator.IsKnown("Infantry"));
			Assert.IsFalse(UnitCreator.IsKnown("Dragon"));
			Assert.IsFalse(UnitCreator.IsKnown(null));
			CollectionAssert.AreEquivalent(TestData.UnitTypes().ToList(), UnitCreator.Types.ToList());
		}
	}
}
