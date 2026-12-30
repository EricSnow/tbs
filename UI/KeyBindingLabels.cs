using System;
using TBS.Core.Localization;
using TBS.UI.Input;

namespace TBS.UI
{
	/// <summary>The texts that show the keyboard commands and their keys (#194), in the player's language.</summary>
	internal static class KeyBindingLabels
	{
		/// <summary>
		/// A key with its modifiers, for example "Shift+Tab" ("Maj+Tab" in French). Keys keep
		/// MonoGame's names, which are those of the keys' labels on an English keyboard.
		/// </summary>
		public static string Key(KeyBinding binding)
		{
			var text = "";
			if (binding.Modifiers.HasFlag(KeyModifiers.Control))
				text += Strings.Key_Ctrl + "+";
			if (binding.Modifiers.HasFlag(KeyModifiers.Alt))
				text += Strings.Key_Alt + "+";
			if (binding.Modifiers.HasFlag(KeyModifiers.Shift))
				text += Strings.Key_Shift + "+";
			return text + binding.Key;
		}

		/// <summary>The name of a command, for example "Next unit".</summary>
		public static string Command(KeyCommand command) => command switch
		{
			KeyCommand.NextUnit => Strings.KeyCommand_NextUnit,
			KeyCommand.PreviousUnit => Strings.KeyCommand_PreviousUnit,
			KeyCommand.TakeBack => Strings.KeyCommand_TakeBack,
			KeyCommand.SkipAITurn => Strings.KeyCommand_SkipAITurn,
			KeyCommand.ScrollLeft => Strings.KeyCommand_ScrollLeft,
			KeyCommand.ScrollRight => Strings.KeyCommand_ScrollRight,
			KeyCommand.ScrollUp => Strings.KeyCommand_ScrollUp,
			KeyCommand.ScrollDown => Strings.KeyCommand_ScrollDown,
			KeyCommand.ToggleFps => Strings.KeyCommand_ToggleFps,
			KeyCommand.ToggleDebugInfo => Strings.KeyCommand_ToggleDebugInfo,
			_ => throw new ArgumentOutOfRangeException(nameof(command), command, null),
		};

		/// <summary>A command's entry on the Key bindings screen, for example "Next unit: Tab".</summary>
		public static string Entry(KeyCommand command, KeyBinding binding) =>
			string.Format(Strings.KeyBindings_Entry, Command(command), Key(binding));

		/// <summary>A command's entry while the player chooses its new key.</summary>
		public static string Waiting(KeyCommand command) => string.Format(Strings.KeyBindings_PressKey, Command(command));

		/// <summary>Why a command can't have a key: <paramref name="usedBy"/> already uses it.</summary>
		public static string AlreadyUsed(KeyBinding binding, KeyCommand usedBy) =>
			string.Format(Strings.KeyBindings_AlreadyUsed, Key(binding), Command(usedBy));

		/// <summary>The battle screen's button to take back the last move, with its key (#224).</summary>
		public static string TakeBackButton(KeyBindings bindings) =>
			string.Format(Strings.Hud_TakeBack, Key(bindings[KeyCommand.TakeBack]));
	}
}
