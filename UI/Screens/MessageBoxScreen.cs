using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TBS.Core.Localization;
using TBS.UI.Input;
using TBS.UI.Layout;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
    /// <summary>
    /// A popup message box screen, used to display "are you sure?"
    /// confirmation messages.
    /// </summary>
    internal class MessageBoxScreen : GameScreen
    {
        #region Fields

	    string _message;
        // Button labels: the one that accepts (OK), then the one that cancels, if any.
        readonly string[] _buttons;
        Texture2D _gradientTexture;

        /// <summary>The text shown above the buttons, which subclasses may change while the box is open.</summary>
        private protected string Message
        {
            get => _message;
            set => _message = value ?? throw new ArgumentNullException(nameof(value));
        }

        #endregion

        #region Events

        public event EventHandler<PlayerIndexEventArgs> Accepted;
        public event EventHandler<PlayerIndexEventArgs> Cancelled;

        #endregion

        #region Initialization


        /// <summary>
        /// Constructor automatically includes the standard "A=ok, B=cancel"
        /// usage text prompt.
        /// </summary>
        public MessageBoxScreen(string message)
            : this(message, true)
        { }


        /// <summary>
        /// Constructor lets the caller specify whether to include the standard
        /// "A=ok, B=cancel" usage text prompt.
        /// </summary>
        public MessageBoxScreen(string message, bool includeUsageText)
            : this(includeUsageText ? message + Strings.MessageBox_Usage : message,
                includeUsageText
                    ? new[] { Strings.MessageBox_OK, Strings.MessageBox_Cancel }
                    : new[] { Strings.MessageBox_OK })
        { }


        /// <summary>
        /// Constructor for a box with its own button labels: the first button
        /// accepts (as Enter does) and the second cancels (as Esc does).
        /// </summary>
        private protected MessageBoxScreen(string message, string[] buttons)
        {
            _message = message;
            _buttons = buttons;

            IsPopup = true;

            TransitionOnTime = TimeSpan.FromSeconds(0.2);
            TransitionOffTime = TimeSpan.FromSeconds(0.2);
        }


        /// <summary>
        /// Loads graphics content for this screen. This uses the art shared
        /// by the whole game, so the picture will remain loaded forever.
        /// Whenever a subsequent MessageBoxScreen tries to load this same picture,
        /// it will just get back another reference to the already loaded data.
        /// </summary>
        public override void LoadContent()
        {
			_gradientTexture = ((TbsGame)ScreenManager.Game).SharedArt.Texture("Menu/Gradient");
        }


        /// <summary>
        /// Takes the gradient from the new skin's shared pictures.
        /// </summary>
        public override void ReloadArt() => LoadContent();


        #endregion

        #region Handle Input


        /// <summary>
        /// Responds to user input, accepting or cancelling the message box: Enter or
        /// Esc, or a click on the OK or Cancel button (#24).
        /// </summary>
        public override void HandleInput(InputState input)
        {
            PlayerIndex playerIndex;

            // We pass in our ControllingPlayer, which may either be null (to
            // accept input from any player) or a specific index. If we pass a null
            // controlling player, the InputState helper returns to us which player
            // actually provided the input. We pass that through to our Accepted and
            // Cancelled events, so they can tell which player triggered them.
            if (input.IsMenuSelect(ControllingPlayer, out playerIndex))
                OnAccept(playerIndex);
            else if (input.IsMenuCancel(ControllingPlayer, out playerIndex))
                OnCancel(playerIndex);
            else if (ScreenState == ScreenState.Active && MouseTracker.Get().Clicked(MouseButton.Left))
            {
                // Clicks are ignored while the box fades in or out.
                var player = ControllingPlayer ?? PlayerIndex.One;
                switch (MenuPointer.IndexAt(MouseTracker.Get().Position, Layout().Buttons))
                {
                    case 0:
                        OnAccept(player);
                        break;
                    case 1:
                        OnCancel(player);
                        break;
                }
            }
        }


        /// <summary>Raises <see cref="Accepted"/> and closes the box.</summary>
        protected virtual void OnAccept(PlayerIndex playerIndex)
        {
            Accepted?.Invoke(this, new PlayerIndexEventArgs(playerIndex));
            ExitScreen();
        }


        /// <summary>Raises <see cref="Cancelled"/> and closes the box.</summary>
        protected virtual void OnCancel(PlayerIndex playerIndex)
        {
            Cancelled?.Invoke(this, new PlayerIndexEventArgs(playerIndex));
            ExitScreen();
        }


        #endregion

        #region Draw


        /// <summary>Where the box, its text and its buttons go on the screen.</summary>
        MessageBoxLayout Layout()
        {
            var font = ScreenManager.Font;
            var viewport = ScreenManager.GraphicsDevice.Viewport;
            return MessageBoxLayout.Compute(
                new Point(viewport.Width, viewport.Height),
                font.MeasureString(_message),
                _buttons.Select(b => font.MeasureString(b)).ToList());
        }


        /// <summary>
        /// Draws the message box.
        /// </summary>
        public override void Draw(GameTime gameTime)
        {
            var spriteBatch = ScreenManager.SpriteBatch;
			var font = ScreenManager.Font;

            // Darken down any other screens that were drawn beneath the popup.
            ScreenManager.FadeBackBufferToBlack(TransitionAlpha * 2 / 3);

            var layout = Layout();
            var hovered = MenuPointer.IndexAt(MouseTracker.Get().Position, layout.Buttons);

            // Fade the popup alpha during transitions.
			var color = Color.White * TransitionAlpha;

            spriteBatch.Begin();

            // Draw the background rectangle, the message and the buttons.
            spriteBatch.Draw(_gradientTexture, layout.Box, color);
            spriteBatch.DrawString(font, _message, layout.Text, color);
            for (var i = 0; i < _buttons.Length; i++)
            {
                var bounds = layout.Buttons[i];
                var label = font.MeasureString(_buttons[i]);
                spriteBatch.Draw(_gradientTexture, bounds, (i == hovered ? Color.DarkGoldenrod : Color.DimGray) * TransitionAlpha);
                spriteBatch.DrawString(font, _buttons[i],
                    new Vector2(bounds.X + (bounds.Width - label.X) / 2, bounds.Y + (bounds.Height - label.Y) / 2),
                    (i == hovered ? Color.Yellow : Color.White) * TransitionAlpha);
            }

            spriteBatch.End();
        }


        #endregion
    }
}
