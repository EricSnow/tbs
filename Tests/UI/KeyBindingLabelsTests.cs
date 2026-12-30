using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework.Input;
using TBS.Core.Localization;
using TBS.UI;
using TBS.UI.Input;

namespace TBS.Tests.UI
{
	[TestClass]
	public class KeyBindingLabelsTests
	{
		[TestCleanup]
		public void BackToEnglish()
		{
			Languages.Apply("en");
			TestData.UseEnglish();
		}

		[TestMethod]
		public void Key_IsItsModifiersThenItsName()
		{
			Assert.AreEqual("Tab", KeyBindingLabels.Key(new KeyBinding(Keys.Tab)));
			Assert.AreEqual("Shift+Tab", KeyBindingLabels.Key(new KeyBinding(Keys.Tab, KeyModifiers.Shift)));
			Assert.AreEqual("Ctrl+Alt+Shift+F5", KeyBindingLabels.Key(new KeyBinding(Keys.F5, KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Shift)));
		}

		[TestMethod]
		public void Key_TranslatesTheModifiers()
		{
			Languages.Apply("fr");
			Assert.AreEqual("Ctrl+Maj+Z", KeyBindingLabels.Key(new KeyBinding(Keys.Z, KeyModifiers.Control | KeyModifiers.Shift)));

			Languages.Apply("es");
			Assert.AreEqual("Ctrl+Alt+Mayús+Z", KeyBindingLabels.Key(new KeyBinding(Keys.Z, KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Shift)));
		}

		[TestMethod]
		public void EveryCommand_HasAName()
		{
			foreach (var command in KeyBindings.Commands)
			{
				var name = KeyBindingLabels.Command(command);
				Assert.IsFalse(string.IsNullOrEmpty(name), command.ToString());
				Assert.AreNotEqual(command.ToString(), name, "translated, not the command's code name");
			}
			Assert.AreEqual("Next unit", KeyBindingLabels.Command(KeyCommand.NextUnit));
		}

		[TestMethod]
		public void Command_Unknown_Throws()
		{
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => KeyBindingLabels.Command((KeyCommand)99));
		}

		[TestMethod]
		public void Entry_IsTheCommandAndItsKey()
		{
			var bindings = new KeyBindings();
			var previous = KeyCommand.PreviousUnit;

			Assert.AreEqual("Previous unit: Shift+Tab", KeyBindingLabels.Entry(previous, bindings[previous]));

			Languages.Apply("fr");
			Assert.AreEqual("Unité précédente : Maj+Tab", KeyBindingLabels.Entry(previous, bindings[previous]));
		}

		[TestMethod]
		public void Waiting_AsksForAKey()
		{
			Assert.AreEqual("Next unit: press a key (Escape cancels)", KeyBindingLabels.Waiting(KeyCommand.NextUnit));
		}

		[TestMethod]
		public void AlreadyUsed_NamesTheKeyAndTheCommandUsingIt()
		{
			var next = KeyCommand.NextUnit;

			Assert.AreEqual("Tab is already used by \"Next unit\".", KeyBindingLabels.AlreadyUsed(new KeyBinding(Keys.Tab), next));
		}

		[TestMethod]
		public void TakeBackButton_ShowsTheChosenKey()
		{
			var bindings = new KeyBindings();
			var takeBack = KeyCommand.TakeBack;
			Assert.AreEqual("Take back last move (Ctrl+Z)", KeyBindingLabels.TakeBackButton(bindings));

			Assert.IsTrue(bindings.TryChange(takeBack, new KeyBinding(Keys.Back), out _));

			Assert.AreEqual("Take back last move (Back)", KeyBindingLabels.TakeBackButton(bindings));
			Languages.Apply("es");
			Assert.AreEqual("Deshacer el último movimiento (Back)", KeyBindingLabels.TakeBackButton(bindings));
		}
	}
}
