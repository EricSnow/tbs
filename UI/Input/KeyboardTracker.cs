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
