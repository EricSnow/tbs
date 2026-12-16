using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Players;
using TBS.Core.Units;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class UnitAnimationsTests
	{
		private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(400);

		private static Unit Infantry() => TestData.Catalog().Create("Infantry", new Player(1, 1), Vector2.Zero);

		[TestMethod]
		public void ASlide_FinishesAfterItsDuration()
		{
			var animations = new UnitAnimations();
			var unit = Infantry();

			Assert.IsFalse(animations.Update(Frame), "nothing sliding");
			Assert.IsFalse(animations.Any);

			animations.Start(unit, new Vector2(10, 10), 1000);
			Assert.IsTrue(animations.Any);
			Assert.IsTrue(animations.Contains(unit));
			Assert.IsFalse(animations.Update(Frame));
			Assert.IsFalse(animations.Update(Frame));
			Assert.IsTrue(animations.Update(Frame), "1200 ms >= 1000 ms");
			Assert.IsFalse(animations.Any);
			Assert.IsFalse(animations.Contains(unit));
			Assert.IsFalse(animations.Update(Frame), "finished");
		}

		[TestMethod]
		public void DrawPosition_SlidesFromTheStartToTheTarget()
		{
			var animations = new UnitAnimations();
			var unit = Infantry();
			var target = new Vector2(100, 50);

			Assert.AreEqual(target, animations.DrawPosition(unit, target), "not sliding");

			animations.Start(unit, Vector2.Zero, 1000);
			Assert.AreEqual(Vector2.Zero, animations.DrawPosition(unit, target), "start");
			animations.Update(TimeSpan.FromMilliseconds(250));
			Assert.AreEqual(new Vector2(25, 12.5f), animations.DrawPosition(unit, target), "a quarter of the way");
			animations.Update(TimeSpan.FromMilliseconds(750));
			Assert.AreEqual(target, animations.DrawPosition(unit, target), "finished");
		}

		[TestMethod]
		public void Units_SlideIndependently()
		{
			var animations = new UnitAnimations();
			var quick = Infantry();
			var slow = Infantry();
			animations.Start(quick, Vector2.Zero, 100);
			animations.Start(slow, Vector2.Zero, 1000);

			Assert.IsTrue(animations.Update(TimeSpan.FromMilliseconds(200)), "the quick one finished");

			Assert.IsFalse(animations.Contains(quick));
			Assert.IsTrue(animations.Contains(slow));
			Assert.AreEqual(new Vector2(20, 0), animations.DrawPosition(slow, new Vector2(100, 0)));
		}

		[TestMethod]
		public void Start_AgainRestartsTheSlide()
		{
			var animations = new UnitAnimations();
			var unit = Infantry();
			animations.Start(unit, Vector2.Zero, 1000);
			animations.Update(TimeSpan.FromMilliseconds(900));

			animations.Start(unit, new Vector2(50, 0), 1000);

			Assert.AreEqual(new Vector2(50, 0), animations.DrawPosition(unit, new Vector2(100, 0)));
		}

		[TestMethod]
		public void Start_RejectsBadValues()
		{
			var animations = new UnitAnimations();

			Assert.ThrowsExactly<ArgumentNullException>(() => animations.Start(null, Vector2.Zero, 100));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => animations.Start(Infantry(), Vector2.Zero, 0));
		}
	}
}
