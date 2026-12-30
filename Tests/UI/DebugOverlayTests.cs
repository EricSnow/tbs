using System;
using System.IO;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TBS.Core.IO;
using TBS.Core.Localization;
using TBS.Core.Settings;
using TBS.UI;
using TBS.UI.Input;

namespace TBS.Tests.UI
{
	[TestClass]
	public class DebugOverlayTests
	{
		private const string Folder = @"C:\Game\Settings";
		private static readonly string SettingsFile = Path.Combine(Folder, "settings.xml");

		private IFileSystem _fileSystem;
		private SettingsManager _settings;
		private MemoryStream _written;
		private KeyboardTracker _keyboard;

		[TestInitialize]
		public void SetUp()
		{
			_fileSystem = A.Fake<IFileSystem>();
			_settings = new SettingsManager(_fileSystem, Folder);
			_written = null;
			A.CallTo(() => _fileSystem.Create(SettingsFile + ".tmp")).ReturnsLazily(() => _written = new MemoryStream());

			var activity = A.Fake<IGameActivity>();
			A.CallTo(() => activity.IsActive).Returns(true);
			_keyboard = new KeyboardTracker(activity);
			_keyboard.Update(new KeyboardState());
		}

		private void ExistingSettings(GeneralSettings settings)
		{
			var stream = new MemoryStream();
			Serializer.Write(settings, stream);
			var bytes = stream.ToArray();
			A.CallTo(() => _fileSystem.OpenRead(SettingsFile)).ReturnsLazily(() => new MemoryStream(bytes));
		}

		private GeneralSettings Saved() => Serializer.Read<GeneralSettings>(new MemoryStream(_written.ToArray()));

		private void Press(params Keys[] keys)
		{
			_keyboard.Update(new KeyboardState(keys));
		}

		[TestMethod]
		public void IsOffByDefault()
		{
			var overlay = DebugOverlay.FromSettings(new GeneralSettings());

			Assert.IsFalse(overlay.ShowFps);
			Assert.IsFalse(overlay.ShowDebugInfo);
		}

		[TestMethod]
		public void FromSettings_UsesTheSavedChoices()
		{
			var overlay = DebugOverlay.FromSettings(new GeneralSettings { ShowFps = true, ShowDebugInfo = false });
			Assert.IsTrue(overlay.ShowFps);
			Assert.IsFalse(overlay.ShowDebugInfo);

			overlay = DebugOverlay.FromSettings(new GeneralSettings { ShowFps = false, ShowDebugInfo = true });
			Assert.IsFalse(overlay.ShowFps);
			Assert.IsTrue(overlay.ShowDebugInfo);
		}

		[TestMethod]
		public void FrameRate_IsTheFramesDrawnInTheLastFullSecond()
		{
			var overlay = new DebugOverlay(true, false);
			Assert.AreEqual(0, overlay.FrameRate);

			for (var i = 0; i < 60; ++i)
			{
				overlay.FrameDrawn();
				overlay.Update(TimeSpan.FromSeconds(1 / 60.0 - 0.0001));
			}
			Assert.AreEqual(0, overlay.FrameRate, "a second has not passed yet");

			overlay.FrameDrawn();
			overlay.Update(TimeSpan.FromMilliseconds(10));
			Assert.AreEqual(61, overlay.FrameRate);

			// The next second starts counting from zero.
			for (var i = 0; i < 30; ++i)
				overlay.FrameDrawn();
			overlay.Update(TimeSpan.FromSeconds(1));
			Assert.AreEqual(30, overlay.FrameRate);
		}

		[TestMethod]
		public void F3_TogglesTheFrameRateAndSavesIt()
		{
			ExistingSettings(new GeneralSettings { Width = 1280, Height = 720, Language = "fr" });
			var overlay = new DebugOverlay(false, false);

			Press(Keys.F3);
			Assert.IsTrue(overlay.HandleInput(_keyboard, new KeyBindings(), _settings));

			Assert.IsTrue(overlay.ShowFps);
			Assert.IsFalse(overlay.ShowDebugInfo);
			var saved = Saved();
			Assert.IsTrue(saved.ShowFps);
			Assert.IsFalse(saved.ShowDebugInfo);
			Assert.AreEqual(1280, saved.Width, "other settings are kept");
			Assert.AreEqual("fr", saved.Language, "other settings are kept");
		}

		[TestMethod]
		public void F4_TogglesTheDebugInformationAndSavesIt()
		{
			var overlay = new DebugOverlay(true, true);

			Press(Keys.F4);
			Assert.IsTrue(overlay.HandleInput(_keyboard, new KeyBindings(), _settings));

			Assert.IsTrue(overlay.ShowFps);
			Assert.IsFalse(overlay.ShowDebugInfo);
			Assert.IsTrue(Saved().ShowFps);
			Assert.IsFalse(Saved().ShowDebugInfo);
		}

		[TestMethod]
		public void HoldingTheKey_TogglesOnlyOnce()
		{
			var overlay = new DebugOverlay(false, false);

			Press(Keys.F3, Keys.F4);
			Assert.IsTrue(overlay.HandleInput(_keyboard, new KeyBindings(), _settings));
			Press(Keys.F3, Keys.F4);
			Assert.IsFalse(overlay.HandleInput(_keyboard, new KeyBindings(), _settings));

			Assert.IsTrue(overlay.ShowFps);
			Assert.IsTrue(overlay.ShowDebugInfo);
			A.CallTo(() => _fileSystem.Create(A<string>._)).MustHaveHappenedOnceExactly();
		}

		[TestMethod]
		public void OtherKeys_ChangeNothingAndSaveNothing()
		{
			var overlay = new DebugOverlay(false, false);

			Press(Keys.A);
			Assert.IsFalse(overlay.HandleInput(_keyboard, new KeyBindings(), _settings));

			Assert.IsFalse(overlay.ShowFps);
			Assert.IsFalse(overlay.ShowDebugInfo);
			A.CallTo(() => _fileSystem.Create(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void TheKeysThePlayerChose_AreUsed()
		{
			var keys = new KeyBindings();
			keys.TryChange(KeyCommand.ToggleFps, new KeyBinding(Keys.F, KeyModifiers.Control), out _);
			var overlay = new DebugOverlay(false, false);

			Press(Keys.F3);
			Assert.IsFalse(overlay.HandleInput(_keyboard, keys, _settings), "F3 no longer shows the frame rate");

			Press(Keys.LeftControl, Keys.F);
			Assert.IsTrue(overlay.HandleInput(_keyboard, keys, _settings));
			Assert.IsTrue(overlay.ShowFps);
		}

		[TestMethod]
		public void SaveFailures_AreReported()
		{
			A.CallTo(() => _fileSystem.Create(A<string>._)).Throws(new UnauthorizedAccessException("Access denied."));
			var overlay = new DebugOverlay(false, false);

			Press(Keys.F3);
			Assert.IsTrue(overlay.HandleInput(_keyboard, new KeyBindings(), _settings), "the overlay still changes");

			Assert.IsTrue(overlay.ShowFps);
			Assert.AreEqual("Access denied.", overlay.LastSaveError);

			A.CallTo(() => _fileSystem.Create(A<string>._)).ReturnsLazily(() => new MemoryStream());
			Assert.IsTrue(overlay.Save(_settings));
			Assert.IsNull(overlay.LastSaveError);
		}

		[TestMethod]
		public void FpsText()
		{
			var overlay = new DebugOverlay(true, false);
			for (var i = 0; i < 42; ++i)
				overlay.FrameDrawn();
			overlay.Update(TimeSpan.FromSeconds(1));

			Assert.AreEqual("FPS: 42", overlay.FpsText);
		}

		[TestMethod]
		public void DebugInfoText()
		{
			var text = DebugOverlay.DebugInfoText(512 * 1024, new Vector2(-50, 80), 3.5f);

			Assert.AreEqual("Memory: 512 KB  Camera: (-50, 80)  Path: 3.5", text);
		}
	}
}
