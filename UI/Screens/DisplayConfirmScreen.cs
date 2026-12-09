using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// Asks the player to keep new display settings, counting down to reverting them
	/// (#9): Enter or "Keep" raises <see cref="MessageBoxScreen.Accepted"/>; Esc,
	/// "Revert" or the end of the countdown raises <see cref="MessageBoxScreen.Cancelled"/>.
	/// </summary>
	internal sealed class DisplayConfirmScreen : MessageBoxScreen
	{
		private readonly DisplayChangeCountdown _countdown = new DisplayChangeCountdown();

		public DisplayConfirmScreen()
			: base(string.Empty, new[] { Strings.DisplayConfirm_Keep, Strings.DisplayConfirm_Revert })
		{
			ShowSecondsLeft();
		}

		/// <summary>
		/// Counts down even when the window isn't active, since the player may not be
		/// able to see it. Once the box is closing, the choice is already made.
		/// </summary>
		public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
		{
			base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
			if (IsExiting)
				return;

			var expired = _countdown.Update(gameTime.ElapsedGameTime);
			ShowSecondsLeft();
			if (expired)
				OnCancel(ControllingPlayer ?? PlayerIndex.One);
		}

		/// <summary>
		/// Ignores input once the box is closing: the countdown may have run out
		/// earlier in the same frame, and the settings must not be both kept and reverted.
		/// </summary>
		public override void HandleInput(InputState input)
		{
			if (!IsExiting)
				base.HandleInput(input);
		}

		private void ShowSecondsLeft()
		{
			Message = string.Format(Strings.DisplayConfirm_Message, _countdown.SecondsLeft) + Strings.DisplayConfirm_Usage;
		}
	}
}
