using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework.Input;
using TBS.UI.Input;

namespace TBS.Tests.UI
{
	[TestClass]
	public class KeyCaptureTests
	{
		private KeyboardTracker _keyboard;
		private KeyCapture _capture;

		[TestInitialize]
		public void SetUp()
		{
			var activity = A.Fake<IGameActivity>();
			A.CallTo(() => activity.IsActive).Returns(true);
			_keyboard = new KeyboardTracker(activity);
			_keyboard.Update(new KeyboardState());
			_capture = new KeyCapture();
		}

		private KeyCaptureResult Press(out KeyBinding binding, params Keys[] keys)
		{
			_keyboard.Update(new KeyboardState(keys));
			return _capture.Update(_keyboard, out binding);
		}

		[TestMethod]
		public void TheKeyThatStartedIt_IsIgnored()
		{
			// Enter chose the command in this same frame.
			Assert.AreEqual(KeyCaptureResult.Waiting, Press(out _, Keys.Enter));
			Assert.AreEqual(KeyCaptureResult.Waiting, Press(out _, Keys.Enter), "still held");
		}

		[TestMethod]
		public void AKey_IsChosen_WithItsModifiers()
		{
			Press(out _);
			Assert.AreEqual(KeyCaptureResult.Waiting, Press(out _, Keys.LeftShift), "Shift alone waits for a key");

			Assert.AreEqual(KeyCaptureResult.Chosen, Press(out var binding, Keys.LeftShift, Keys.F5));
			Assert.AreEqual(new KeyBinding(Keys.F5, KeyModifiers.Shift), binding);
		}

		[TestMethod]
		public void Escape_Cancels()
		{
			Press(out _);

			Assert.AreEqual(KeyCaptureResult.Cancelled, Press(out _, Keys.Escape));
			Press(out _);
			Assert.AreEqual(KeyCaptureResult.Cancelled, Press(out _, Keys.LeftShift, Keys.Escape), "with a modifier too");
		}

		[TestMethod]
		public void NothingPressed_KeepsWaiting()
		{
			Press(out _);

			Assert.AreEqual(KeyCaptureResult.Waiting, Press(out var binding));
			Assert.AreEqual(default, binding);
		}
	}
}
