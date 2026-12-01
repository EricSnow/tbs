using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace TBS.Input
{
	/// <summary>
	/// Reads the state of the input devices. Wraps MonoGame's static Keyboard,
	/// Mouse, GamePad and TouchPanel classes so input handling can be tested.
	/// </summary>
	interface IInputDevices
	{
		KeyboardState GetKeyboardState();
		MouseState GetMouseState();
		GamePadState GetGamePadState(PlayerIndex playerIndex);
		TouchCollection GetTouchState();

		/// <summary>Reads every gesture that is waiting to be processed.</summary>
		IList<GestureSample> ReadGestures();
	}

	/// <summary>
	/// <see cref="IInputDevices"/> for the real devices, through MonoGame.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Thin pass-through to MonoGame's static input classes.")]
	sealed class MonoGameInputDevices : IInputDevices
	{
		public static readonly MonoGameInputDevices Instance = new MonoGameInputDevices();

		private MonoGameInputDevices()
		{
		}

		public KeyboardState GetKeyboardState() => Keyboard.GetState();
		public MouseState GetMouseState() => Mouse.GetState();
		public GamePadState GetGamePadState(PlayerIndex playerIndex) => GamePad.GetState(playerIndex);
		public TouchCollection GetTouchState() => TouchPanel.GetState();

		public IList<GestureSample> ReadGestures()
		{
			var gestures = new List<GestureSample>();
			while (TouchPanel.IsGestureAvailable)
				gestures.Add(TouchPanel.ReadGesture());
			return gestures;
		}
	}
}
