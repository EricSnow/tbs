using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;

namespace TBS.Tests
{
	[TestClass]
	public class SpriteTests
	{
		private static GameTime Elapsed(int milliseconds) =>
			new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(milliseconds));

		[TestMethod]
		public void FrameSize_DividesTheSheetIntoVersionsAndAnimations()
		{
			var sprite = new Sprite(null, 120, 96, 4, 6, 200, 6);

			Assert.AreEqual(20, sprite.Width);
			Assert.AreEqual(24, sprite.Height);
			Assert.AreEqual(4, sprite.Versions);
			Assert.AreEqual(6, sprite.Animations);
			Assert.AreEqual(200, sprite.Speed);
			Assert.AreEqual(2, sprite.Version, "the version wraps around the number of versions");
		}

		[TestMethod]
		public void SourceRectangle_PicksTheVersionRowAndAnimationColumn()
		{
			var sprite = new Sprite(null, 60, 48, 2, 3, 100, 1);

			Assert.AreEqual(new Rectangle(0, 24, 20, 24), sprite.SourceRectangle(), "default version");
			Assert.AreEqual(new Rectangle(0, 0, 20, 24), sprite.SourceRectangle(0));

			sprite.Update(Elapsed(100));
			Assert.AreEqual(new Rectangle(20, 0, 20, 24), sprite.SourceRectangle(0));
		}

		[TestMethod]
		public void Update_AdvancesOneFramePerSpeedAndLoops()
		{
			var sprite = new Sprite(null, 30, 10, 1, 3, 100, 0);

			sprite.Update(Elapsed(60));
			Assert.AreEqual(0, sprite.SourceRectangle().X, "60 ms");
			sprite.Update(Elapsed(60));
			Assert.AreEqual(10, sprite.SourceRectangle().X, "120 ms");
			sprite.Update(Elapsed(100));
			Assert.AreEqual(20, sprite.SourceRectangle().X, "220 ms");
			sprite.Update(Elapsed(100));
			Assert.AreEqual(0, sprite.SourceRectangle().X, "loops after the last frame");
		}

		[TestMethod]
		public void Update_WithoutAnimations_DoesNothing()
		{
			var sprite = new Sprite(null, 30, 10, 1, 1, 100, 0) { Animations = 0 };

			sprite.Update(Elapsed(1000));

			Assert.AreEqual(0, sprite.SourceRectangle().X);
		}

		[TestMethod]
		public void DrawPosition_SlidesFromTheAnimationStartToTheTarget()
		{
			var unit = UnitCreator.Unit("Infantry", new Player(1, 1), Vector2.Zero);
			var target = new Vector2(100, 50);

			Assert.AreEqual(target, unit.DrawPosition(target), "not animating");

			unit.Animate(Vector2.Zero, 1000);
			Assert.AreEqual(Vector2.Zero, unit.DrawPosition(target), "start");
			unit.UpdateAnimation(Elapsed(250));
			Assert.AreEqual(new Vector2(25, 12.5f), unit.DrawPosition(target), "a quarter of the way");
			unit.UpdateAnimation(Elapsed(750));
			Assert.AreEqual(target, unit.DrawPosition(target), "finished");
		}
	}
}
