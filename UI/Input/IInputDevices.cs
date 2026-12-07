using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace TBS.UI.Input
{
	/// <summary>
	/// Reads the state of the input devices. Wraps MonoGame's static Keyboard,
	/// Mouse, GamePad and TouchPanel classes so input handling can be tested.
	/// </summary>
	internal interface IInputDevices
	{
		KeyboardState GetKeyboardState();
		MouseState GetMouseState();
		GamePadState GetGamePadState(PlayerIndex playerIndex);
		TouchCollection GetTouchState();

		/// <summary>Reads every gesture that is waiting to be processed.</summary>
		IList<GestureSample> ReadGestures();
	}
}
