using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TBS.Screens;

namespace TBS
{
	class Clavier
	{
		private static Clavier _instance;
		public static Clavier Get()
		{ return _instance ?? (_instance = new Clavier()); }

		private Clavier()
		{ }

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

		private void OnTextInput(object sender, TextInputEventArgs e)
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
		{ return Static.Game.IsActive && _newState.IsKeyDown(button); }

		public bool Released(Keys button)
		{ return Static.Game.IsActive && _newState.IsKeyUp(button); }

		public bool NewPress(Keys button)
		{ return Static.Game.IsActive && _oldState.IsKeyUp(button) && _newState.IsKeyDown(button); }

		public bool NewPress()
		{ return Static.Game.IsActive && _newState.GetPressedKeys().Length > _oldState.GetPressedKeys().Length; }

		public bool NewRelease(Keys button)
		{ return Static.Game.IsActive && _oldState.IsKeyDown(button) && _newState.IsKeyUp(button); }

		public bool NewRelease()
		{ return Static.Game.IsActive && _newState.GetPressedKeys().Length < _oldState.GetPressedKeys().Length; }

		public bool Press()
		{ return Static.Game.IsActive && _newState.GetPressedKeys().Length != 0; }

		public bool NoPress()
		{ return Static.Game.IsActive && !_newState.GetPressedKeys().Any(); }

		public override string ToString()
		{ return _newState.ToString(); }
	}
}
