using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace TBS.UI.Input
{
	/// <summary>
	/// <see cref="IInputDevices"/> for the real devices, through MonoGame.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Thin pass-through to MonoGame's static input classes.")]
	internal sealed class MonoGameInputDevices : IInputDevices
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
