using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Input;
using TBS.Core.Settings;

namespace TBS.UI.Input
{
	/// <summary>
	/// Which key does each <see cref="KeyCommand"/> (#194): the defaults, or what the
	/// player chose. No two commands share a key.
	/// </summary>
	internal sealed class KeyBindings
	{
		/// <summary>The keys the game starts with.</summary>
		public static readonly IReadOnlyDictionary<KeyCommand, KeyBinding> Defaults = new Dictionary<KeyCommand, KeyBinding>
		{
			[KeyCommand.NextUnit] = new KeyBinding(Keys.Tab),
			[KeyCommand.PreviousUnit] = new KeyBinding(Keys.Tab, KeyModifiers.Shift),
			[KeyCommand.TakeBack] = new KeyBinding(Keys.Z, KeyModifiers.Control),
			[KeyCommand.SkipAITurn] = new KeyBinding(Keys.Enter),
			[KeyCommand.ScrollLeft] = new KeyBinding(Keys.Left),
			[KeyCommand.ScrollRight] = new KeyBinding(Keys.Right),
			[KeyCommand.ScrollUp] = new KeyBinding(Keys.Up),
			[KeyCommand.ScrollDown] = new KeyBinding(Keys.Down),
			[KeyCommand.ToggleFps] = new KeyBinding(Keys.F3),
			[KeyCommand.ToggleDebugInfo] = new KeyBinding(Keys.F4),
		};

		/// <summary>Every command, in the order the Key bindings screen lists them.</summary>
		public static readonly IReadOnlyList<KeyCommand> Commands = Enum.GetValues<KeyCommand>();

		private readonly Dictionary<KeyCommand, KeyBinding> _keys;

		/// <summary>Creates the default bindings.</summary>
		public KeyBindings()
		{
			_keys = new Dictionary<KeyCommand, KeyBinding>(Defaults);
		}

		/// <summary>The key that does <paramref name="command"/>.</summary>
		public KeyBinding this[KeyCommand command] => _keys[command];

		/// <summary>
		/// Whether a command may use <paramref name="binding"/>: a key that isn't only a
		/// modifier, and not Escape, which always opens the pause menu.
		/// </summary>
		public static bool IsAllowed(KeyBinding binding) =>
			binding.Key != Keys.None && binding.Key != Keys.Escape && !KeyBinding.IsModifier(binding.Key);

		/// <summary>Gives <paramref name="command"/> a new key, unless another command already uses it.</summary>
		/// <param name="usedBy">The command already using the key, when refused.</param>
		/// <returns>Whether the key was changed.</returns>
		/// <exception cref="ArgumentException">The binding isn't <see cref="IsAllowed"/>.</exception>
		public bool TryChange(KeyCommand command, KeyBinding binding, out KeyCommand usedBy)
		{
			if (!IsAllowed(binding))
				throw new ArgumentException($"{binding} can't be bound to a command.", nameof(binding));

			foreach (var (other, key) in _keys)
				if (other != command && key == binding)
				{
					usedBy = other;
					return false;
				}

			usedBy = default;
			_keys[command] = binding;
			return true;
		}

		/// <summary>Puts every command back on its default key.</summary>
		public void RestoreDefaults()
		{
			foreach (var (command, binding) in Defaults)
				_keys[command] = binding;
		}

		/// <summary>
		/// Reads the keys saved in the settings. A command that isn't saved, or whose key
		/// can't be read or isn't allowed, keeps its default; unknown commands are ignored.
		/// If the result would put two commands on one key (a file edited by hand, or a new
		/// command whose default key the player already uses), every command gets its default.
		/// </summary>
		public static KeyBindings FromSettings(IEnumerable<KeyBindingSetting> saved)
		{
			var bindings = new KeyBindings();
			foreach (var setting in saved ?? Enumerable.Empty<KeyBindingSetting>())
				if (setting != null && Enum.TryParse(setting.Command, out KeyCommand command) && Enum.IsDefined(command)
					&& command.ToString() == setting.Command
					&& KeyBinding.TryParse(setting.Key, out var binding) && IsAllowed(binding))
					bindings._keys[command] = binding;

			if (bindings._keys.Values.Distinct().Count() != bindings._keys.Count)
				bindings.RestoreDefaults();
			return bindings;
		}

		/// <summary>
		/// The keys to save in the settings: only those the player changed, so that a
		/// command the player never changed follows the game's default if it changes.
		/// </summary>
		public List<KeyBindingSetting> ToSettings() =>
			Commands.Where(command => _keys[command] != Defaults[command])
				.Select(command => new KeyBindingSetting { Command = command.ToString(), Key = _keys[command].ToString() })
				.ToList();
	}
}
