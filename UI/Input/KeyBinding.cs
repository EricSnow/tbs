using System;
using Microsoft.Xna.Framework.Input;

namespace TBS.UI.Input
{
	/// <summary>A key with the modifiers held with it, for example Shift+Tab (#194).</summary>
	internal readonly record struct KeyBinding(Keys Key, KeyModifiers Modifiers = KeyModifiers.None)
	{
		private const char Separator = '+';

		// The settings file's names for the modifiers, in the order they are written.
		private static readonly (KeyModifiers Modifier, string Name)[] ModifierNames =
		{
			(KeyModifiers.Control, "Ctrl"),
			(KeyModifiers.Alt, "Alt"),
			(KeyModifiers.Shift, "Shift"),
		};

		/// <summary>Whether <paramref name="key"/> is Shift, Ctrl or Alt, which only go with another key.</summary>
		public static bool IsModifier(Keys key) =>
			key is Keys.LeftShift or Keys.RightShift or Keys.LeftControl or Keys.RightControl or Keys.LeftAlt or Keys.RightAlt;

		/// <summary>The text saved in the settings, for example "Ctrl+Shift+Z"; not shown to the player.</summary>
		public override string ToString()
		{
			var text = "";
			foreach (var (modifier, name) in ModifierNames)
				if (Modifiers.HasFlag(modifier))
					text += name + Separator;
			return text + Key;
		}

		/// <summary>
		/// Reads text written by <see cref="ToString"/>: modifiers (each once), then one key
		/// that isn't itself a modifier.
		/// </summary>
		/// <returns>Whether <paramref name="text"/> was a key binding.</returns>
		public static bool TryParse(string text, out KeyBinding binding)
		{
			binding = default;
			if (string.IsNullOrEmpty(text))
				return false;

			var parts = text.Split(Separator);
			var modifiers = KeyModifiers.None;
			for (var i = 0; i < parts.Length - 1; ++i)
			{
				var modifier = Array.Find(ModifierNames, m => m.Name == parts[i]).Modifier;
				if (modifier == KeyModifiers.None || modifiers.HasFlag(modifier))
					return false;
				modifiers |= modifier;
			}

			// Enum.TryParse also takes numbers and lists ("5", "A, B"), which aren't keys here.
			var keyName = parts[^1];
			if (!Enum.TryParse(keyName, out Keys key) || !Enum.IsDefined(key) || key.ToString() != keyName
				|| key == Keys.None || IsModifier(key))
				return false;

			binding = new KeyBinding(key, modifiers);
			return true;
		}
	}
}
