using System.IO;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core;
using TBS.Core.Maps;
using TBS.Core.Settings;
using TBS.UI.Input;
using TBS.UI.ScreenManagement;

namespace TBS.Tests
{
	/// <summary>
	/// The constructors and shared instances the game uses, which point at the real
	/// game folders and devices. These tests only check the wiring; nothing is read.
	/// </summary>
	[TestClass]
	public class DefaultsTests
	{
		[TestMethod]
		public void MapStore_SavesInTheUserMapsFolder()
		{
			Assert.AreEqual(Path.Combine(GamePaths.UserMapsDirectory, "x.txt"), new MapStore().UserPathFor("x"));
		}

		[TestMethod]
		public void MapStore_ReadsTheBundledMapsFolder()
		{
			// No map has this name in either folder, so the bundled path is used.
			Assert.AreEqual(Path.Combine(GamePaths.MapsDirectory, "no such map 0f3c.txt"), new MapStore().PathFor("no such map 0f3c"));
		}

		[TestMethod]
		public void SettingsManager_UsesTheGameSettingsFolder()
		{
			Assert.AreEqual(GamePaths.SettingsDirectory, new SettingsManager().Directory);
		}

		[TestMethod]
		public void InputHelpers_AreSharedOnceInitialized()
		{
			var activity = A.Fake<IGameActivity>();
			A.CallTo(() => activity.IsActive).Returns(true);

			MouseTracker.Initialize(activity);
			KeyboardTracker.Initialize(activity);

			Assert.AreSame(MouseTracker.Get(), MouseTracker.Get());
			Assert.AreSame(KeyboardTracker.Get(), KeyboardTracker.Get());
			Assert.AreEqual(0, MouseTracker.Get().X, "uses the activity it was given (active, so the mouse position counts)");
		}

		[TestMethod]
		public void InputState_CreatesStateForEveryPlayer()
		{
			var input = new InputState();

			Assert.AreEqual(InputState.MaxInputs, input.CurrentKeyboardStates.Length);
			Assert.AreEqual(InputState.MaxInputs, input.GamePadWasConnected.Length);
		}
	}
}
