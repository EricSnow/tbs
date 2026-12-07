using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// Popup shown over the gameplay screen when the game ends, saying who won and on
	/// which day. Enter (or Space, or A/Start on a gamepad) returns to the main menu;
	/// Escape does nothing, so the game can't be left in a finished state.
	/// </summary>
	internal class GameOverScreen : MessageBoxScreen
	{
		public GameOverScreen(string message)
			: base(message + "\n\n" + Strings.GameOver_ReturnToMenu, false)
		{ }

		public override void HandleInput(InputState input)
		{
			// Ignore input while the popup fades in, so a key held down from the
			// winning move doesn't skip the message.
			if (ScreenState != ScreenState.Active)
				return;

			PlayerIndex playerIndex;
			if (input.IsMenuSelect(ControllingPlayer, out playerIndex))
				LoadingScreen.Load(ScreenManager, false, null, new BackgroundScreen(), new MainMenuScreen());
		}
	}
}
