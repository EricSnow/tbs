using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Settings;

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
		public void MapStore_UsesTheGameMapsFolder()
		{
			Assert.AreEqual(Path.Combine(GamePaths.MapsDirectory, "x.txt"), new MapStore().PathFor("x"));
		}

		[TestMethod]
		public void SettingsManager_UsesTheGameSettingsFolder()
		{
			Assert.AreEqual(GamePaths.SettingsDirectory, new SettingsManager().Directory);
		}

		[TestMethod]
		public void InputHelpers_AreShared()
		{
			Assert.AreSame(MouseInput.Get(), MouseInput.Get());
			Assert.AreSame(KeyboardInput.Get(), KeyboardInput.Get());
		}

		[TestMethod]
		public void InputState_CreatesStateForEveryPlayer()
		{
			var input = new ScreenManager.InputState();

			Assert.AreEqual(ScreenManager.InputState.MaxInputs, input.CurrentKeyboardStates.Length);
			Assert.AreEqual(ScreenManager.InputState.MaxInputs, input.GamePadWasConnected.Length);
		}
	}
}
