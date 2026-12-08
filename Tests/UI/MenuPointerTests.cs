using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Layout;

namespace TBS.Tests.UI
{
	[TestClass]
	public class MenuPointerTests
	{
		private static readonly Rectangle[] Entries =
		{
			new Rectangle(100, 160, 200, 30),
			new Rectangle(120, 190, 160, 30),
		};

		[TestMethod]
		public void IndexAt_FindsTheItemUnderThePoint()
		{
			Assert.AreEqual(0, MenuPointer.IndexAt(new Point(100, 160), Entries));
			Assert.AreEqual(1, MenuPointer.IndexAt(new Point(279, 219), Entries));
		}

		[TestMethod]
		public void IndexAt_OutsideEveryItem_IsMinusOne()
		{
			Assert.AreEqual(-1, MenuPointer.IndexAt(new Point(110, 200), Entries), "left of the shorter entry");
			Assert.AreEqual(-1, MenuPointer.IndexAt(new Point(200, 220), Entries), "just below");
			Assert.AreEqual(-1, MenuPointer.IndexAt(new Point(-1, -1), Entries), "window not active");
			Assert.AreEqual(-1, MenuPointer.IndexAt(new Point(150, 170), new Rectangle[0]));
		}

		[TestMethod]
		public void Hover_TheFirstPosition_DoesntCount()
		{
			var pointer = new MenuPointer();

			Assert.IsNull(pointer.Hover(new Point(150, 170), Entries));
		}

		[TestMethod]
		public void Hover_MovingOntoAnItem_ReturnsIt()
		{
			var pointer = new MenuPointer();
			pointer.Hover(new Point(10, 10), Entries);

			Assert.AreEqual(0, pointer.Hover(new Point(150, 170), Entries));
			Assert.AreEqual(1, pointer.Hover(new Point(150, 200), Entries));
		}

		[TestMethod]
		public void Hover_AStillMouse_DoesntCount()
		{
			var pointer = new MenuPointer();
			pointer.Hover(new Point(10, 10), Entries);
			pointer.Hover(new Point(150, 170), Entries);

			Assert.IsNull(pointer.Hover(new Point(150, 170), Entries));
		}

		[TestMethod]
		public void Hover_MovingOffTheItems_ReturnsNull()
		{
			var pointer = new MenuPointer();
			pointer.Hover(new Point(150, 170), Entries);

			Assert.IsNull(pointer.Hover(new Point(5, 5), Entries));
		}

		[TestMethod]
		public void EntryBounds_TextIsCentredVerticallyOnThePosition()
		{
			Assert.AreEqual(new Rectangle(100, 160, 200, 30), MenuPointer.EntryBounds(new Vector2(100.7f, 175f), 200, 30));
		}
	}
}
