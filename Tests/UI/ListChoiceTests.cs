using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class ListChoiceTests
	{
		[TestMethod]
		public void Constructor_RejectsNull()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => new ListChoice(null));
		}

		[TestMethod]
		public void Empty_ShowsNothingAndIgnoresStepsAndRemovals()
		{
			var choice = new ListChoice([]);

			choice.Step(1);
			choice.Step(-1);
			choice.RemoveCurrent();

			Assert.IsTrue(choice.IsEmpty);
			Assert.IsNull(choice.Current);
		}

		[TestMethod]
		public void Current_IsTheFirstItemAtFirst()
		{
			var choice = new ListChoice(["a", "b", "c"]);

			Assert.IsFalse(choice.IsEmpty);
			Assert.AreEqual("a", choice.Current);
		}

		[TestMethod]
		public void Step_WithOneItem_StaysOnIt()
		{
			var choice = new ListChoice(["a"]);

			choice.Step(1);
			Assert.AreEqual("a", choice.Current);
			choice.Step(-1);
			Assert.AreEqual("a", choice.Current);
		}

		[TestMethod]
		public void Step_MovesForwardAndWrapsToTheFirst()
		{
			var choice = new ListChoice(["a", "b", "c"]);

			choice.Step(1);
			Assert.AreEqual("b", choice.Current);
			choice.Step(1);
			Assert.AreEqual("c", choice.Current);
			choice.Step(1);
			Assert.AreEqual("a", choice.Current);
		}

		[TestMethod]
		public void Step_MovesBackAndWrapsToTheLast()
		{
			var choice = new ListChoice(["a", "b", "c"]);

			choice.Step(-1);
			Assert.AreEqual("c", choice.Current);
			choice.Step(-1);
			Assert.AreEqual("b", choice.Current);
		}

		[TestMethod]
		public void Items_AreAllTheNames_WithoutTheRemovedOnes()
		{
			var choice = new ListChoice(["a", "b", "c"]);
			choice.Step(1);
			CollectionAssert.AreEqual(new[] { "a", "b", "c" }, choice.Items.ToArray());

			choice.RemoveCurrent();
			CollectionAssert.AreEqual(new[] { "a", "c" }, choice.Items.ToArray());
		}

		[TestMethod]
		public void RemoveCurrent_First_ShowsTheNext()
		{
			var choice = new ListChoice(["a", "b", "c"]);

			choice.RemoveCurrent();

			Assert.AreEqual("b", choice.Current);
			choice.Step(1);
			Assert.AreEqual("c", choice.Current);
			choice.Step(1);
			Assert.AreEqual("b", choice.Current, "only two items are left");
		}

		[TestMethod]
		public void RemoveCurrent_Middle_ShowsTheNext()
		{
			var choice = new ListChoice(["a", "b", "c"]);
			choice.Step(1);

			choice.RemoveCurrent();

			Assert.AreEqual("c", choice.Current);
			choice.Step(1);
			Assert.AreEqual("a", choice.Current);
		}

		[TestMethod]
		public void RemoveCurrent_Last_WrapsToTheFirst()
		{
			var choice = new ListChoice(["a", "b", "c"]);
			choice.Step(-1);

			choice.RemoveCurrent();

			Assert.AreEqual("a", choice.Current);
			choice.Step(-1);
			Assert.AreEqual("b", choice.Current);
		}

		[TestMethod]
		public void RemoveCurrent_Everything_LeavesItEmpty()
		{
			var choice = new ListChoice(["a", "b"]);

			choice.RemoveCurrent();
			choice.RemoveCurrent();

			Assert.IsTrue(choice.IsEmpty);
			Assert.IsNull(choice.Current);
		}
	}
}
