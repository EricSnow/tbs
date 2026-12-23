using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class BackgroundSleepTests
	{
		[TestMethod]
		public void Duration_LetsTheDisplayCountdownShowEverySecond()
		{
			// The countdown keeps running without focus, so it gets one step per sleep.
			var countdown = new DisplayChangeCountdown();
			var shown = countdown.SecondsLeft;

			while (!countdown.Expired)
			{
				countdown.Update(BackgroundSleep.Duration);
				Assert.IsTrue(shown - countdown.SecondsLeft <= 1, $"Jumped from {shown} to {countdown.SecondsLeft}.");
				shown = countdown.SecondsLeft;
			}
		}

		[TestMethod]
		public void Duration_IsLongerThanAFrame()
		{
			Assert.IsTrue(BackgroundSleep.Duration > TimeSpan.FromSeconds(1 / 60d));
		}
	}
}
