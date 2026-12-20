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
		/// <summary>The waypoints of a slide from one position straight to another.</summary>
		private static Vector2[] Line(float fromX, float toX) => new[] { new Vector2(fromX, 0), new Vector2(toX, 0) };

		private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(400);

		private static Unit Infantry() => TestData.Catalog().Create("Infantry", new Player(1, 1), Point.Zero);

		[TestMethod]
		public void ASlide_FinishesAfterItsDuration()
		{
			var animations = new UnitAnimations();
			var unit = Infantry();

			Assert.IsFalse(animations.Update(Frame), "nothing sliding");
			Assert.IsFalse(animations.Any);

			animations.Start(unit, Line(0, 100), 1000);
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

			animations.Start(unit, new[] { Vector2.Zero, target }, 1000);
			Assert.AreEqual(Vector2.Zero, animations.DrawPosition(unit, target), "start");
			animations.Update(TimeSpan.FromMilliseconds(250));
			Assert.AreEqual(new Vector2(25, 12.5f), animations.DrawPosition(unit, target), "a quarter of the way");
			animations.Update(TimeSpan.FromMilliseconds(750));
			Assert.AreEqual(target, animations.DrawPosition(unit, target), "finished");
		}

		[TestMethod]
		[DataRow(0, 0f, 0f)]
		[DataRow(250, 16f, 0f)]
		[DataRow(500, 32f, 0f)]
		[DataRow(750, 32f, 16f)]
		[DataRow(1000, 32f, 32f)]
		public void DrawPosition_FollowsTheWaypointsRoundACorner(int milliseconds, float x, float y)
		{
			var animations = new UnitAnimations();
			var unit = Infantry();
			var target = new Vector2(32, 32);
			animations.Start(unit, new[] { Vector2.Zero, new Vector2(32, 0), target }, 1000);

			animations.Update(TimeSpan.FromMilliseconds(milliseconds));

			Assert.AreEqual(new Vector2(x, y), animations.DrawPosition(unit, target));
		}

		[TestMethod]
		public void Units_SlideIndependently()
		{
			var animations = new UnitAnimations();
			var quick = Infantry();
			var slow = Infantry();
			animations.Start(quick, Line(0, 100), 100);
			animations.Start(slow, Line(0, 100), 1000);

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
			animations.Start(unit, Line(0, 100), 1000);
			animations.Update(TimeSpan.FromMilliseconds(900));

			animations.Start(unit, Line(50, 100), 1000);

			Assert.AreEqual(new Vector2(50, 0), animations.DrawPosition(unit, new Vector2(100, 0)));
		}

		[TestMethod]
		public void Start_RejectsBadValues()
		{
			var animations = new UnitAnimations();

			Assert.ThrowsExactly<ArgumentNullException>(() => animations.Start(null, Line(0, 100), 100));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => animations.Start(Infantry(), Line(0, 100), 0));
			Assert.ThrowsExactly<ArgumentNullException>(() => animations.Start(Infantry(), null, 100));
			Assert.ThrowsExactly<ArgumentException>(() => animations.Start(Infantry(), new[] { Vector2.Zero }, 100));
		}
	}
}
