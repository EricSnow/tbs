using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI.Layout;

namespace TBS.Tests.UI
{
	[TestClass]
	public class MenuTargetTests
	{
		private static readonly Rectangle[] Entries = { new Rectangle(100, 0, 200, 30), new Rectangle(150, 30, 100, 30) };
		private static readonly MenuTarget Left = new MenuTarget(new Rectangle(60, 0, 20, 30), 0, -1);
		private static readonly MenuTarget Right = new MenuTarget(new Rectangle(290, 0, 20, 30), 0, 1);

		/// <summary>The entry and step under a point, or null.</summary>
		private static (int Entry, int Step)? At(int x, int y)
		{
			var targets = MenuTarget.All(Entries, new[] { Left, Right });
			var index = MenuPointer.IndexAt(new Point(x, y), targets.Select(t => t.Bounds).ToList());
			return index < 0 ? null : (targets[index].Entry, targets[index].Step);
		}

		[TestMethod]
		public void EveryEntryAndArrow_CanBePointedAt()
		{
			Assert.AreEqual((0, -1), At(65, 10), "the left arrow");
			Assert.AreEqual((0, 1), At(305, 10), "the right arrow");
			Assert.AreEqual((0, 0), At(200, 10), "the entry between them");
			Assert.AreEqual((1, 0), At(200, 40), "an entry without arrows");
			Assert.IsNull(At(90, 10), "the gap beside an arrow");
		}

		[TestMethod]
		public void AnArrowOverALongText_Wins()
		{
			Assert.AreEqual((0, 1), At(295, 10));
		}
	}
}
