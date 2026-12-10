using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class LifeLabelTests
	{
		[TestMethod]
		public void Digits_OneToNine_AreOneDigit()
		{
			CollectionAssert.AreEqual(new[] { 7 }, (System.Collections.ICollection)LifeLabel.Digits(7));
			CollectionAssert.AreEqual(new[] { 1 }, (System.Collections.ICollection)LifeLabel.Digits(1));
		}

		[TestMethod]
		public void Digits_Ten_IsOneThenZero()
		{
			CollectionAssert.AreEqual(new[] { 1, 0 }, (System.Collections.ICollection)LifeLabel.Digits(10));
		}

		[TestMethod]
		public void Offset_TheNumberEndsAtTheTilesRightEdge()
		{
			Assert.AreEqual(-8, LifeLabel.Offset(0, 1), "one digit: as before");
			Assert.AreEqual(-16, LifeLabel.Offset(0, 2));
			Assert.AreEqual(-8, LifeLabel.Offset(1, 2));
		}
	}
}
