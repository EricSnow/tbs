using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class UnitSpriteFilesTests
	{
		[TestMethod]
		public void EveryUnitInUnitsJson_HasASprite()
		{
			CollectionAssert.AreEquivalent(TestData.UnitTypes().ToList(), UnitSpriteFiles.Names.Keys.ToList());
		}

		[TestMethod]
		public void Catalog_KnowsTheUnitTypes()
		{
			var catalog = TestData.Catalog();
			Assert.IsTrue(catalog.IsKnown("Infantry"));
			Assert.IsFalse(catalog.IsKnown("Dragon"));
			Assert.IsFalse(catalog.IsKnown(null));
			CollectionAssert.AreEquivalent(TestData.UnitTypes().ToList(), catalog.Types.ToList());
		}
	}
}
