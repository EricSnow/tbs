using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class DisplayChangeCountdownTests
	{
		[TestMethod]
		public void New_LastsFiveSeconds()
		{
			var countdown = new DisplayChangeCountdown();

			Assert.AreEqual(5, countdown.SecondsLeft);
			Assert.IsFalse(countdown.Expired);
		}

		[TestMethod]
		public void SecondsLeft_RoundsUp()
		{
			var countdown = new DisplayChangeCountdown();

			countdown.Update(TimeSpan.FromSeconds(0.1));
			Assert.AreEqual(5, countdown.SecondsLeft);

			countdown.Update(TimeSpan.FromSeconds(0.9));
			Assert.AreEqual(4, countdown.SecondsLeft);

			countdown.Update(TimeSpan.FromSeconds(3.5));
			Assert.AreEqual(1, countdown.SecondsLeft);
		}

		[TestMethod]
		public void Update_ReportsRunningOutOnlyOnce()
		{
			var countdown = new DisplayChangeCountdown(TimeSpan.FromSeconds(1));

			Assert.IsFalse(countdown.Update(TimeSpan.FromSeconds(0.6)));
			Assert.IsTrue(countdown.Update(TimeSpan.FromSeconds(0.6)));
			Assert.IsTrue(countdown.Expired);
			Assert.AreEqual(0, countdown.SecondsLeft);

			Assert.IsFalse(countdown.Update(TimeSpan.FromSeconds(1)));
			Assert.IsTrue(countdown.Expired);
		}

		[TestMethod]
		public void Update_RunsOutExactlyAtTheEnd()
		{
			var countdown = new DisplayChangeCountdown(TimeSpan.FromSeconds(2));

			Assert.IsTrue(countdown.Update(TimeSpan.FromSeconds(2)));
			Assert.AreEqual(0, countdown.SecondsLeft);
		}

		[TestMethod]
		public void Update_WithNoTimePassed_ChangesNothing()
		{
			var countdown = new DisplayChangeCountdown();

			Assert.IsFalse(countdown.Update(TimeSpan.Zero));
			Assert.AreEqual(5, countdown.SecondsLeft);
		}

		[TestMethod]
		public void Update_RejectsNegativeTime()
		{
			var countdown = new DisplayChangeCountdown();

			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => countdown.Update(TimeSpan.FromSeconds(-1)));
		}

		[TestMethod]
		public void New_RejectsANonPositiveDuration()
		{
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new DisplayChangeCountdown(TimeSpan.Zero));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new DisplayChangeCountdown(TimeSpan.FromSeconds(-1)));
		}
	}
}
