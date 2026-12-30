using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TBS.UI.Screens;

namespace TBS.UI.Input
{
	internal class KeyboardTracker
	{
		private static KeyboardTracker _instance;

		/// <summary>The game's keyboard, created by <see cref="Initialize"/> when the game starts.</summary>
		/// <exception cref="InvalidOperationException"><see cref="Initialize"/> hasn't been called.</exception>
		public static KeyboardTracker Get() =>
			_instance ?? throw new InvalidOperationException("KeyboardTracker.Initialize must be called first; TbsGame does this when it starts.");

		/// <summary>Creates the shared instance returned by <see cref="Get"/>.</summary>
		/// <param name="activity">Whether the game has focus.</param>
		internal static void Initialize(IGameActivity activity) => _instance = new KeyboardTracker(activity);

		private readonly IGameActivity _activity;

		/// <summary>
		/// Creates a keyboard helper. The game uses the shared instance from <see cref="Get"/>;
		/// tests create their own.
		/// </summary>
		/// <param name="activity">Whether the game has focus; input is ignored while it doesn't.</param>
		internal KeyboardTracker(IGameActivity activity)
		{ _activity = activity; }

		public EventHandler<PlayerIndexEventArgs> TextEntered { get; set; }

		public string Text { get; set; }
		private bool _getText;
		public bool GetText
		{
			get { return _getText; }
			set
			{
				TextEntered = null;
				Text = "";
				_getText = value;
			}
		}
		private KeyboardState _oldState, _newState;

		/// <summary>
		/// Subscribes to the window's text input, which applies the user's keyboard
		/// layout, Shift/Caps Lock and dead keys for us.
		/// </summary>
		public void Attach(GameWindow window)
		{
			window.TextInput += OnTextInput;
		}

		internal void OnTextInput(object sender, TextInputEventArgs e)
		{
			if (!_getText)
				return;

			if (e.Key == Keys.Back || e.Character == '\b')
			{
				if (Text.Length == 0)
					return;
				Text = Text.Remove(Text.Length - 1, 1);
			}
			else if (!char.IsControl(e.Character))
				Text += e.Character;
			else
				return;

			TextEntered?.Invoke(this, null);
		}

		public void Update(KeyboardState state)
		{
			_oldState = _newState;
			_newState = state;
		}

		public bool Pressed(Keys button)
		{ return _activity.IsActive && _newState.IsKeyDown(button); }

		public bool Released(Keys button)
		{ return _activity.IsActive && _newState.IsKeyUp(button); }

		public bool NewPress(Keys button)
		{ return _activity.IsActive && _oldState.IsKeyUp(button) && _newState.IsKeyDown(button); }

		/// <summary>The modifiers held now, left or right alike.</summary>
		public KeyModifiers Modifiers()
		{
			var modifiers = KeyModifiers.None;
			if (Pressed(Keys.LeftControl) || Pressed(Keys.RightControl))
				modifiers |= KeyModifiers.Control;
			if (Pressed(Keys.LeftAlt) || Pressed(Keys.RightAlt))
				modifiers |= KeyModifiers.Alt;
			if (Pressed(Keys.LeftShift) || Pressed(Keys.RightShift))
				modifiers |= KeyModifiers.Shift;
			return modifiers;
		}

		/// <summary>
		/// Whether the binding's key is held with exactly its modifiers (#194), so that
		/// Tab and Shift+Tab are different commands.
		/// </summary>
		public bool Pressed(KeyBinding binding)
		{ return Pressed(binding.Key) && Modifiers() == binding.Modifiers; }

		/// <summary>Whether the binding's key has just been pressed, with exactly its modifiers held.</summary>
		public bool NewPress(KeyBinding binding)
		{ return NewPress(binding.Key) && Modifiers() == binding.Modifiers; }

		/// <summary>
		/// A key, other than a modifier, that has just been pressed, with the modifiers held
		/// with it; for choosing a command's key (#194).
		/// </summary>
		/// <returns>Whether there was one.</returns>
		public bool TryGetNewKey(out KeyBinding binding)
		{
			foreach (var key in _newState.GetPressedKeys())
				if (!KeyBinding.IsModifier(key) && NewPress(key))
				{
					binding = new KeyBinding(key, Modifiers());
					return true;
				}
			binding = default;
			return false;
		}

		public bool NewPress()
		{ return _activity.IsActive && _newState.GetPressedKeys().Length > _oldState.GetPressedKeys().Length; }

		public bool NewRelease(Keys button)
		{ return _activity.IsActive && _oldState.IsKeyDown(button) && _newState.IsKeyUp(button); }

		public bool NewRelease()
		{ return _activity.IsActive && _newState.GetPressedKeys().Length < _oldState.GetPressedKeys().Length; }

		public bool Press()
		{ return _activity.IsActive && _newState.GetPressedKeys().Length != 0; }

		public bool NoPress()
		{ return _activity.IsActive && !_newState.GetPressedKeys().Any(); }

		public override string ToString()
		{ return _newState.ToString(); }
	}
}
