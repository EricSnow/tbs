using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework.Input;
using TBS.UI.Input;

namespace TBS.Tests.UI
{
	[TestClass]
	public class KeyBindingTests
	{
		[TestMethod]
		public void ToString_WritesTheModifiersThenTheKey()
		{
			Assert.AreEqual("Tab", new KeyBinding(Keys.Tab).ToString());
			Assert.AreEqual("Shift+Tab", new KeyBinding(Keys.Tab, KeyModifiers.Shift).ToString());
			Assert.AreEqual("Ctrl+Alt+Shift+F5", new KeyBinding(Keys.F5, KeyModifiers.Shift | KeyModifiers.Alt | KeyModifiers.Control).ToString());
		}

		[TestMethod]
		[DataRow("Tab", Keys.Tab, (int)KeyModifiers.None)]
		[DataRow("Shift+Tab", Keys.Tab, (int)KeyModifiers.Shift)]
		[DataRow("Ctrl+Z", Keys.Z, (int)KeyModifiers.Control)]
		[DataRow("Alt+Shift+Left", Keys.Left, (int)(KeyModifiers.Alt | KeyModifiers.Shift))]
		[DataRow("Shift+Ctrl+F3", Keys.F3, (int)(KeyModifiers.Shift | KeyModifiers.Control))]
		public void TryParse_ReadsAKeyWithModifiers(string text, Keys key, int modifiers)
		{
			Assert.IsTrue(KeyBinding.TryParse(text, out var binding));
			Assert.AreEqual(new KeyBinding(key, (KeyModifiers)modifiers), binding);
		}

		[TestMethod]
		[DataRow((string)null)]
		[DataRow("")]
		[DataRow("Shift+")]
		[DataRow("+Tab")]
		[DataRow("tab")]
		[DataRow("Shift+Shift+Tab")]
		[DataRow("Win+Tab")]
		[DataRow("5")]
		[DataRow("A, B")]
		[DataRow("None")]
		[DataRow("LeftShift")]
		[DataRow("Ctrl+RightAlt")]
		public void TryParse_RefusesWhatIsntAKeyBinding(string text)
		{
			Assert.IsFalse(KeyBinding.TryParse(text, out _));
		}

		[TestMethod]
		public void TryParse_ReadsWhatToStringWrites()
		{
			var original = new KeyBinding(Keys.OemPlus, KeyModifiers.Control | KeyModifiers.Shift);

			Assert.IsTrue(KeyBinding.TryParse(original.ToString(), out var copy));
			Assert.AreEqual(original, copy);
		}

		[TestMethod]
		[DataRow(Keys.LeftShift, true)]
		[DataRow(Keys.RightShift, true)]
		[DataRow(Keys.LeftControl, true)]
		[DataRow(Keys.RightControl, true)]
		[DataRow(Keys.LeftAlt, true)]
		[DataRow(Keys.RightAlt, true)]
		[DataRow(Keys.Tab, false)]
		[DataRow(Keys.LeftWindows, false)]
		public void IsModifier(Keys key, bool expected)
		{
			Assert.AreEqual(expected, KeyBinding.IsModifier(key));
		}
	}
}
