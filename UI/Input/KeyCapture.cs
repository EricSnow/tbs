using Microsoft.Xna.Framework.Input;

namespace TBS.UI.Input
{
	/// <summary>
	/// Waits for the player to press a command's new key (#194). Escape cancels, so it
	/// can't be chosen; Shift, Ctrl and Alt alone don't count, as they go with the key.
	/// </summary>
	internal sealed class KeyCapture
	{
		private bool _started;

		/// <summary>
		/// Looks for the new key, once a frame. The first call only starts: the key that
		/// chose the command (Enter) may have just been pressed in the same frame.
		/// </summary>
		/// <param name="binding">The new key, when <see cref="KeyCaptureResult.Chosen"/>.</param>
		public KeyCaptureResult Update(KeyboardTracker keyboard, out KeyBinding binding)
		{
			binding = default;
			if (!_started)
			{
				_started = true;
				return KeyCaptureResult.Waiting;
			}
			if (!keyboard.TryGetNewKey(out var pressed))
				return KeyCaptureResult.Waiting;
			if (pressed.Key == Keys.Escape)
				return KeyCaptureResult.Cancelled;
			binding = pressed;
			return KeyCaptureResult.Chosen;
		}
	}
}
