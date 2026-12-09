using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class DisplayChoiceTests
	{
		static readonly Point Small = new Point(800, 600);
		static readonly Point Medium = new Point(1280, 720);
		static readonly Point Large = new Point(1920, 1080);
		static readonly Point[] Resolutions = { Small, Medium, Large };

		static DisplayChoice Windowed(Point resolution) =>
			new DisplayChoice(Resolutions, new DisplaySettings(false, resolution));

		[TestMethod]
		public void New_ChoosesAndAcceptsTheCurrentSettings()
		{
			var current = new DisplaySettings(true, Medium);
			var choice = new DisplayChoice(Resolutions, current);

			Assert.AreEqual(current, choice.Chosen);
			Assert.AreEqual(current, choice.Accepted);
			Assert.IsFalse(choice.HasChanges);
			Assert.IsFalse(choice.AwaitingConfirmation);
		}

		[TestMethod]
		public void New_RejectsAResolutionNotOnTheList()
		{
			Assert.ThrowsExactly<ArgumentException>(() => Windowed(new Point(1, 1)));
			Assert.ThrowsExactly<ArgumentNullException>(() => new DisplayChoice(null, new DisplaySettings(false, Small)));
		}

		[TestMethod]
		public void StepResolution_MovesAlongTheListAndWraps()
		{
			var choice = Windowed(Medium);

			choice.StepResolution(1);
			Assert.AreEqual(Large, choice.Chosen.Resolution);
			choice.StepResolution(1);
			Assert.AreEqual(Small, choice.Chosen.Resolution);
			choice.StepResolution(-1);
			Assert.AreEqual(Large, choice.Chosen.Resolution);
		}

		[TestMethod]
		public void StepResolution_SwitchesToAWindow()
		{
			var choice = new DisplayChoice(Resolutions, new DisplaySettings(true, Medium));

			choice.StepResolution(1);

			Assert.AreEqual(new DisplaySettings(false, Large), choice.Chosen);
		}

		[TestMethod]
		public void Choosing_ChangesOnlyTheChosenSettings()
		{
			var choice = Windowed(Small);

			choice.ToggleFullScreen();

			Assert.AreEqual(new DisplaySettings(true, Small), choice.Chosen);
			Assert.AreEqual(new DisplaySettings(false, Small), choice.Accepted);
			Assert.IsTrue(choice.HasChanges);
		}

		[TestMethod]
		public void Choosing_BackToTheAcceptedSettings_LeavesNoChanges()
		{
			var choice = Windowed(Small);

			choice.ToggleFullScreen();
			choice.ToggleFullScreen();

			Assert.IsFalse(choice.HasChanges);
		}

		[TestMethod]
		public void Apply_WithoutChanges_HasNothingToApply()
		{
			var choice = Windowed(Small);

			Assert.IsFalse(choice.Apply());
			Assert.IsFalse(choice.AwaitingConfirmation);
		}

		[TestMethod]
		public void Apply_WithChanges_WaitsForConfirmation()
		{
			var choice = Windowed(Small);
			choice.StepResolution(1);

			Assert.IsTrue(choice.Apply());
			Assert.IsTrue(choice.AwaitingConfirmation);
			Assert.AreEqual(new DisplaySettings(false, Small), choice.Accepted);
		}

		[TestMethod]
		public void Keep_AcceptsTheAppliedSettings()
		{
			var choice = Windowed(Small);
			choice.StepResolution(1);
			choice.Apply();

			choice.Keep();

			Assert.AreEqual(new DisplaySettings(false, Medium), choice.Accepted);
			Assert.AreEqual(new DisplaySettings(false, Medium), choice.Chosen);
			Assert.IsFalse(choice.AwaitingConfirmation);
			Assert.IsFalse(choice.HasChanges);
		}

		[TestMethod]
		public void Revert_GoesBackToTheAcceptedSettings()
		{
			var choice = new DisplayChoice(Resolutions, new DisplaySettings(true, Small));
			choice.StepResolution(1);
			choice.Apply();

			choice.Revert();

			Assert.AreEqual(new DisplaySettings(true, Small), choice.Chosen);
			Assert.AreEqual(new DisplaySettings(true, Small), choice.Accepted);
			Assert.IsFalse(choice.AwaitingConfirmation);
			Assert.IsFalse(choice.HasChanges);
		}

		[TestMethod]
		public void WhileAwaitingConfirmation_NothingElseCanBeChosenOrApplied()
		{
			var choice = Windowed(Small);
			choice.ToggleFullScreen();
			choice.Apply();

			Assert.ThrowsExactly<InvalidOperationException>(() => choice.ToggleFullScreen());
			Assert.ThrowsExactly<InvalidOperationException>(() => choice.StepResolution(1));
			Assert.ThrowsExactly<InvalidOperationException>(() => choice.Apply());
		}

		[TestMethod]
		public void KeepAndRevert_NeedAnAppliedChange()
		{
			var choice = Windowed(Small);

			Assert.ThrowsExactly<InvalidOperationException>(() => choice.Keep());
			Assert.ThrowsExactly<InvalidOperationException>(() => choice.Revert());
		}
	}
}
