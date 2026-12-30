using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework.Input;
using TBS.Core.Settings;
using TBS.UI.Input;

namespace TBS.Tests.UI
{
	[TestClass]
	public class KeyBindingsTests
	{
		private static KeyBindingSetting Saved(string command, string key) => new KeyBindingSetting { Command = command, Key = key };

		[TestMethod]
		public void Defaults_AreTheKeysTheGameHadBefore()
		{
			var bindings = new KeyBindings();

			Assert.AreEqual(new KeyBinding(Keys.Tab), bindings[KeyCommand.NextUnit]);
			Assert.AreEqual(new KeyBinding(Keys.Tab, KeyModifiers.Shift), bindings[KeyCommand.PreviousUnit]);
			Assert.AreEqual(new KeyBinding(Keys.Z, KeyModifiers.Control), bindings[KeyCommand.TakeBack]);
			Assert.AreEqual(new KeyBinding(Keys.Enter), bindings[KeyCommand.SkipAITurn]);
			Assert.AreEqual(new KeyBinding(Keys.Left), bindings[KeyCommand.ScrollLeft]);
			Assert.AreEqual(new KeyBinding(Keys.Right), bindings[KeyCommand.ScrollRight]);
			Assert.AreEqual(new KeyBinding(Keys.Up), bindings[KeyCommand.ScrollUp]);
			Assert.AreEqual(new KeyBinding(Keys.Down), bindings[KeyCommand.ScrollDown]);
			Assert.AreEqual(new KeyBinding(Keys.F3), bindings[KeyCommand.ToggleFps]);
			Assert.AreEqual(new KeyBinding(Keys.F4), bindings[KeyCommand.ToggleDebugInfo]);
		}

		[TestMethod]
		public void Defaults_CoverEveryCommand_OnDifferentAllowedKeys()
		{
			CollectionAssert.AreEquivalent(Enum.GetValues<KeyCommand>(), KeyBindings.Defaults.Keys.ToArray());
			CollectionAssert.AllItemsAreUnique(KeyBindings.Defaults.Values.ToArray());
			Assert.IsTrue(KeyBindings.Defaults.Values.All(KeyBindings.IsAllowed));
		}

		[TestMethod]
		public void Commands_AreListedInTheEnumsOrder()
		{
			CollectionAssert.AreEqual(Enum.GetValues<KeyCommand>(), KeyBindings.Commands.ToArray());
		}

		[TestMethod]
		[DataRow(Keys.Escape, (int)KeyModifiers.None)]
		[DataRow(Keys.Escape, (int)KeyModifiers.Shift)]
		[DataRow(Keys.None, (int)KeyModifiers.None)]
		[DataRow(Keys.LeftShift, (int)KeyModifiers.None)]
		[DataRow(Keys.RightControl, (int)KeyModifiers.Alt)]
		public void IsAllowed_RefusesEscapeAndModifiersAlone(Keys key, int modifiers)
		{
			Assert.IsFalse(KeyBindings.IsAllowed(new KeyBinding(key, (KeyModifiers)modifiers)));
		}

		[TestMethod]
		public void TryChange_AFreeKey_ChangesTheCommand()
		{
			var bindings = new KeyBindings();
			var key = new KeyBinding(Keys.N, KeyModifiers.Control);

			Assert.IsTrue(bindings.TryChange(KeyCommand.NextUnit, key, out _));

			Assert.AreEqual(key, bindings[KeyCommand.NextUnit]);
			Assert.AreEqual(new KeyBinding(Keys.Tab, KeyModifiers.Shift), bindings[KeyCommand.PreviousUnit], "the others are unchanged");
		}

		[TestMethod]
		public void TryChange_AKeyAnotherCommandUses_IsRefused_AndSaysWhichCommand()
		{
			var bindings = new KeyBindings();

			Assert.IsFalse(bindings.TryChange(KeyCommand.NextUnit, new KeyBinding(Keys.F3), out var usedBy));

			Assert.AreEqual(KeyCommand.ToggleFps, usedBy);
			Assert.AreEqual(new KeyBinding(Keys.Tab), bindings[KeyCommand.NextUnit]);
		}

		[TestMethod]
		public void TryChange_TheSameKeyWithOtherModifiers_IsAnotherKey()
		{
			var bindings = new KeyBindings();

			Assert.IsTrue(bindings.TryChange(KeyCommand.ToggleFps, new KeyBinding(Keys.Tab, KeyModifiers.Control), out _));
		}

		[TestMethod]
		public void TryChange_TheCommandsOwnKey_IsAccepted()
		{
			var bindings = new KeyBindings();

			Assert.IsTrue(bindings.TryChange(KeyCommand.NextUnit, new KeyBinding(Keys.Tab), out _));
		}

		[TestMethod]
		public void TryChange_AKeyThatIsntAllowed_Throws()
		{
			var bindings = new KeyBindings();

			Assert.ThrowsExactly<ArgumentException>(() => bindings.TryChange(KeyCommand.NextUnit, new KeyBinding(Keys.Escape), out _));
		}

		[TestMethod]
		public void RestoreDefaults_PutsEveryCommandBack()
		{
			var bindings = new KeyBindings();
			bindings.TryChange(KeyCommand.ScrollUp, new KeyBinding(Keys.W), out _);
			bindings.TryChange(KeyCommand.ScrollDown, new KeyBinding(Keys.S), out _);

			bindings.RestoreDefaults();

			Assert.AreEqual(new KeyBinding(Keys.Up), bindings[KeyCommand.ScrollUp]);
			Assert.AreEqual(new KeyBinding(Keys.Down), bindings[KeyCommand.ScrollDown]);
		}

		[TestMethod]
		public void ToSettings_HasOnlyTheChangedCommands()
		{
			var bindings = new KeyBindings();
			Assert.AreEqual(0, bindings.ToSettings().Count);

			bindings.TryChange(KeyCommand.PreviousUnit, new KeyBinding(Keys.Q, KeyModifiers.Alt | KeyModifiers.Shift), out _);
			var saved = bindings.ToSettings();

			Assert.AreEqual(1, saved.Count);
			Assert.AreEqual("PreviousUnit", saved[0].Command);
			Assert.AreEqual("Alt+Shift+Q", saved[0].Key);
		}

		[TestMethod]
		public void FromSettings_ReadsWhatToSettingsWrote()
		{
			var original = new KeyBindings();
			original.TryChange(KeyCommand.ScrollLeft, new KeyBinding(Keys.A), out _);
			original.TryChange(KeyCommand.TakeBack, new KeyBinding(Keys.Back, KeyModifiers.Control), out _);

			var copy = KeyBindings.FromSettings(original.ToSettings());

			foreach (var command in KeyBindings.Commands)
				Assert.AreEqual(original[command], copy[command], command.ToString());
		}

		[TestMethod]
		public void FromSettings_NothingSaved_GivesTheDefaults()
		{
			Assert.AreEqual(new KeyBinding(Keys.Tab), KeyBindings.FromSettings(new List<KeyBindingSetting>())[KeyCommand.NextUnit]);
			Assert.AreEqual(new KeyBinding(Keys.Tab), KeyBindings.FromSettings(null)[KeyCommand.NextUnit]);
		}

		[TestMethod]
		public void FromSettings_TwoCommandsCanSwapKeys()
		{
			var bindings = KeyBindings.FromSettings(new[] { Saved("ToggleFps", "F4"), Saved("ToggleDebugInfo", "F3") });

			Assert.AreEqual(new KeyBinding(Keys.F4), bindings[KeyCommand.ToggleFps]);
			Assert.AreEqual(new KeyBinding(Keys.F3), bindings[KeyCommand.ToggleDebugInfo]);
		}

		[TestMethod]
		public void FromSettings_EntriesThatCantBeRead_KeepTheirDefaults()
		{
			var bindings = KeyBindings.FromSettings(new[]
			{
				null,
				Saved("Fly", "F"),
				Saved("3", "F"),
				Saved(null, "F"),
				Saved("NextUnit", "Shift+"),
				Saved("ToggleFps", "Escape"),
				Saved("ToggleDebugInfo", null),
				Saved("ScrollUp", "W"),
			});

			Assert.AreEqual(new KeyBinding(Keys.Tab), bindings[KeyCommand.NextUnit]);
			Assert.AreEqual(new KeyBinding(Keys.F3), bindings[KeyCommand.ToggleFps]);
			Assert.AreEqual(new KeyBinding(Keys.F4), bindings[KeyCommand.ToggleDebugInfo]);
			Assert.AreEqual(new KeyBinding(Keys.W), bindings[KeyCommand.ScrollUp], "the readable entry is still used");
		}

		[TestMethod]
		public void FromSettings_TwoCommandsOnOneKey_GivesTheDefaults()
		{
			// The player's F3 for the next unit, and a later command whose default is also F3.
			var bindings = KeyBindings.FromSettings(new[] { Saved("NextUnit", "F3"), Saved("ScrollUp", "W") });

			Assert.AreEqual(new KeyBinding(Keys.Tab), bindings[KeyCommand.NextUnit]);
			Assert.AreEqual(new KeyBinding(Keys.Up), bindings[KeyCommand.ScrollUp]);
		}
	}
}
