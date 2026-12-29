using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Layout;

namespace TBS.Tests.UI
{
	[TestClass]
	public class BoardViewTests
	{
		[TestMethod]
		public void RejectsAnEmptyMap()
		{
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new BoardView(new Rectangle(0, 0, 0, 10)));
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new BoardView(new Rectangle(0, 0, 10, 0)));
		}

		[TestMethod]
		public void StartsAtOneToOne_WithTheCameraAtTheMapsTopLeft()
		{
			var view = new BoardView(new Rectangle(-3, -16, 240, 200));

			Assert.AreEqual(1f, view.Scale);
			Assert.AreEqual(new Point(-3, -16), view.Camera);
			Assert.IsFalse(view.CanScroll);
		}

		[TestMethod]
		public void WholeNumberFit_ScalesUpAndCentres()
		{
			var view = new BoardView(new Rectangle(0, 0, 100, 50));

			view.Fit(new Rectangle(0, 0, 400, 400));

			Assert.AreEqual(4f, view.Scale);
			Assert.AreEqual(4, view.RenderScale);
			Assert.AreEqual(new Point(100, 50), view.VisibleSize);
			Assert.AreEqual(new Rectangle(0, 100, 400, 200), view.Destination);
			Assert.AreEqual(new Point(400, 200), view.RenderTargetSize);
			Assert.AreEqual(new Rectangle(0, 0, 400, 400), view.Area);
			Assert.IsFalse(view.CanScroll);
		}

		/// <summary>A 200×110 map (with 10 pixels above its tiles) in a 100×60 view, at 1:1.</summary>
		private static BoardView LargeMap()
		{
			var view = new BoardView(new Rectangle(0, -10, 200, 110));
			view.Fit(new Rectangle(0, 0, 100, 60));
			return view;
		}

		[TestMethod]
		public void CentreOn_PutsThePositionInTheMiddleOfTheView()
		{
			var view = LargeMap();

			view.CentreOn(new Vector2(100, 50));

			Assert.AreEqual(new Point(50, 20), view.Camera);
			Assert.AreEqual(new Vector2(50, 30), view.WorldToScreen(new Vector2(100, 50)));
		}

		[TestMethod]
		public void CentreOn_NearTheCorners_StaysInsideTheMap()
		{
			var view = LargeMap();

			view.CentreOn(new Vector2(5, -5));
			Assert.AreEqual(new Point(0, -10), view.Camera, "top-left");

			view.CentreOn(new Vector2(195, -5));
			Assert.AreEqual(new Point(100, -10), view.Camera, "top-right");

			view.CentreOn(new Vector2(5, 95));
			Assert.AreEqual(new Point(0, 40), view.Camera, "bottom-left");

			view.CentreOn(new Vector2(195, 95));
			Assert.AreEqual(new Point(100, 40), view.Camera, "bottom-right");
		}

		[TestMethod]
		public void CentreOn_AMapThatFits_DoesntMove()
		{
			var view = new BoardView(new Rectangle(-3, -16, 240, 200));
			view.Fit(new Rectangle(0, 0, 800, 600));

			view.CentreOn(new Vector2(200, 150));

			Assert.AreEqual(new Point(-3, -16), view.Camera);
		}

		[TestMethod]
		public void FractionalFit_FillsTheArea_AndRendersAtTheNextWholeScale()
		{
			var view = new BoardView(new Rectangle(0, 0, 100, 50));

			view.Fit(new Rectangle(10, 20, 250, 150));

			Assert.AreEqual(2.5f, view.Scale);
			Assert.AreEqual(3, view.RenderScale);
			Assert.AreEqual(new Rectangle(10, 32, 250, 125), view.Destination);
			Assert.AreEqual(new Point(300, 150), view.RenderTargetSize);
		}

		[TestMethod]
		public void BigMaps_StayAtOneToOne_AndScrollWithinTheirEdges()
		{
			var view = new BoardView(new Rectangle(0, -10, 200, 110));

			view.Fit(new Rectangle(0, 0, 100, 60));

			Assert.AreEqual(1f, view.Scale);
			Assert.AreEqual(1, view.RenderScale);
			Assert.AreEqual(new Point(100, 60), view.VisibleSize);
			Assert.AreEqual(new Rectangle(0, 0, 100, 60), view.Destination);
			Assert.IsTrue(view.CanScroll);
			Assert.AreEqual(new Point(0, -10), view.Camera);

			view.Scroll(new Vector2(-50, -50));
			Assert.AreEqual(new Point(0, -10), view.Camera, "can't scroll past the top-left");

			view.Scroll(new Vector2(1000, 1000));
			Assert.AreEqual(new Point(100, 40), view.Camera, "can't scroll past the bottom-right");

			view.MoveCameraTo(new Vector2(30, 20));
			Assert.AreEqual(new Point(30, 20), view.Camera);
		}

		[TestMethod]
		public void Scroll_IsInScreenPixels()
		{
			// The map is too wide to fit, so it stays at 1:1 and one screen pixel is one map pixel.
			var view = new BoardView(new Rectangle(0, 0, 400, 50));
			view.Fit(new Rectangle(0, 0, 200, 100));
			Assert.AreEqual(1f, view.Scale);

			view.Scroll(new Vector2(10, 0));

			Assert.AreEqual(new Point(10, 0), view.Camera);
		}

		[TestMethod]
		public void GrowingTheWindow_ShowsTheWholeMapAgain()
		{
			var view = new BoardView(new Rectangle(0, 0, 200, 100));
			view.Fit(new Rectangle(0, 0, 100, 100));
			view.Scroll(new Vector2(100, 0));
			Assert.AreEqual(new Point(100, 0), view.Camera);

			view.Fit(new Rectangle(0, 0, 400, 200));

			Assert.AreEqual(2f, view.Scale);
			Assert.AreEqual(new Point(0, 0), view.Camera);
			Assert.IsFalse(view.CanScroll);
		}

		[TestMethod]
		public void AnEmptyArea_IsTreatedAsOnePixel()
		{
			var view = new BoardView(new Rectangle(0, 0, 100, 50));

			view.Fit(new Rectangle(0, 0, 0, -5));

			Assert.AreEqual(1f, view.Scale);
			Assert.AreEqual(new Point(1, 1), view.VisibleSize);
		}

		[TestMethod]
		public void ScreenAndWorldConversions_AreInverse()
		{
			var view = new BoardView(new Rectangle(0, 0, 100, 50));
			view.Fit(new Rectangle(10, 20, 250, 150));

			Assert.AreEqual(new Vector2(10, 20), view.ScreenToWorld(new Point(35, 82)));
			Assert.AreEqual(new Vector2(35, 82), view.WorldToScreen(new Vector2(10, 20)));
		}

		[TestMethod]
		public void Conversions_FollowTheCamera()
		{
			var view = new BoardView(new Rectangle(0, 0, 200, 100));
			view.Fit(new Rectangle(0, 0, 100, 100));
			view.MoveCameraTo(new Vector2(50, 0));

			Assert.AreEqual(new Vector2(60, 5), view.ScreenToWorld(new Point(10, 5)));
			Assert.AreEqual(new Vector2(10, 5), view.WorldToScreen(new Vector2(60, 5)));
		}

		[TestMethod]
		public void TileAt_FindsTheTileUnderTheMouse()
		{
			var view = new BoardView(new Rectangle(0, 0, 100, 50));
			view.Fit(new Rectangle(10, 20, 250, 150));
			var tile = new Point(10, 10);
			var map = new Point(10, 5);

			Assert.AreEqual(new Point(1, 2), view.TileAt(new Point(35, 82), tile, map));
			Assert.AreEqual(new Point(9, 4), view.TileAt(new Point(259, 156), tile, map));
			Assert.IsNull(view.TileAt(new Point(5, 5), tile, map), "outside the map on screen");
			Assert.IsNull(view.TileAt(new Point(-1, -1), tile, map), "no mouse");
		}

		[TestMethod]
		public void TileAt_IgnoresTheSpaceAboveTheFirstRow()
		{
			// Tall sprites on the first row make the world start above the tiles.
			var view = new BoardView(new Rectangle(0, -10, 100, 60));
			view.Fit(new Rectangle(0, 0, 100, 60));
			var tile = new Point(10, 10);
			var map = new Point(10, 5);

			Assert.IsNull(view.TileAt(new Point(5, 5), tile, map));
			Assert.AreEqual(new Point(0, 0), view.TileAt(new Point(5, 15), tile, map));
		}

		[TestMethod]
		public void RenderTransform_MovesTheCameraToTheOriginAndScales()
		{
			var view = new BoardView(new Rectangle(0, 0, 100, 50));
			view.Fit(new Rectangle(0, 0, 400, 400));
			Assert.AreEqual(new Vector2(40, 20), Vector2.Transform(new Vector2(10, 5), view.RenderTransform));

			var scrolling = new BoardView(new Rectangle(0, 0, 200, 100));
			scrolling.Fit(new Rectangle(0, 0, 100, 100));
			scrolling.MoveCameraTo(new Vector2(30, 0));
			Assert.AreEqual(Vector2.Zero, Vector2.Transform(new Vector2(30, 0), scrolling.RenderTransform));
		}

		[TestMethod]
		public void WorldFor_GrowsTheGridForSpritesThatStickOut()
		{
			Assert.AreEqual(new Rectangle(-3, -16, 246, 136),
				BoardView.WorldFor(new Point(10, 5), new Point(24, 24), 40, 30));
			Assert.AreEqual(new Rectangle(0, 0, 240, 120),
				BoardView.WorldFor(new Point(10, 5), new Point(24, 24), 16, 24));
		}

		[TestMethod]
		public void KeepInside_MovesBoxesBackIntoTheWindow()
		{
			var bounds = new Rectangle(0, 0, 100, 100);
			var size = new Point(20, 20);

			Assert.AreEqual(new Point(50, 50), BoardView.KeepInside(new Point(50, 50), size, bounds));
			Assert.AreEqual(new Point(80, 80), BoardView.KeepInside(new Point(90, 90), size, bounds));
			Assert.AreEqual(new Point(0, 10), BoardView.KeepInside(new Point(-5, 10), size, bounds));
			Assert.AreEqual(new Point(0, 0), BoardView.KeepInside(new Point(50, 50), new Point(200, 200), bounds), "too big: top-left wins");
		}

		[TestMethod]
		public void LabelAbove_IsCentredOverTheTile_AndStaysInside()
		{
			var view = new BoardView(new Rectangle(0, 0, 100, 100));
			view.Fit(new Rectangle(0, 50, 200, 200)); // twice the size, 50 pixels down
			var bounds = new Rectangle(0, 0, 200, 300);
			var tile = new Point(10, 10);

			Assert.AreEqual(new Point(90, 140), view.LabelAbove(new Point(5, 5), tile, new Point(40, 10), bounds));
			Assert.AreEqual(new Point(0, 40), view.LabelAbove(new Point(0, 0), tile, new Point(40, 10), bounds), "left edge");
			Assert.AreEqual(new Point(160, 40), view.LabelAbove(new Point(9, 0), tile, new Point(40, 10), bounds), "right edge");
			Assert.AreEqual(new Point(90, 0), view.LabelAbove(new Point(5, 0), tile, new Point(40, 60), bounds), "top edge");
		}
	}
}
