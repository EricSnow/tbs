using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class ArrowFlashTests
	{
		private static (bool Left, bool Right) Pressed(ArrowFlash flash) => (flash.IsPressed(-1), flash.IsPressed(1));

		[TestMethod]
		public void AtFirst_NoArrowIsPressed()
		{
			Assert.AreEqual((false, false), Pressed(new ArrowFlash()));
		}

		[TestMethod]
		[DataRow(-1, true, false)]
		[DataRow(1, false, true)]
		public void Press_ShowsThatArrow(int step, bool left, bool right)
		{
			var flash = new ArrowFlash();

			flash.Press(step);

			Assert.AreEqual((left, right), Pressed(flash));
		}

		[TestMethod]
		public void APressedArrow_GoesBackAfterAMoment()
		{
			var flash = new ArrowFlash();
			flash.Press(1);

			flash.Update(ArrowFlash.Duration / 2);
			Assert.IsTrue(flash.IsPressed(1), "halfway");
			flash.Update(ArrowFlash.Duration / 2);
			Assert.AreEqual((false, false), Pressed(flash));
			flash.Update(ArrowFlash.Duration);
			Assert.AreEqual((false, false), Pressed(flash), "it stays that way");
		}

		[TestMethod]
		public void AnotherPress_StartsAgain()
		{
			var flash = new ArrowFlash();
			flash.Press(1);
			flash.Update(ArrowFlash.Duration * 0.75);

			flash.Press(-1);
			flash.Update(ArrowFlash.Duration * 0.75);

			Assert.AreEqual((true, false), Pressed(flash));
		}
	}
}
