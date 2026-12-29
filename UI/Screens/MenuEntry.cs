using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TBS.UI.Screens
{
    /// <summary>
    /// Helper class represents a single entry in a MenuScreen. By default this
    /// just draws the entry text string, but it can be customized to display menu
    /// entries in different ways. This also provides an event that will be raised
    /// when the menu entry is selected.
    /// </summary>
    internal class MenuEntry
    {
        #region Fields

        /// <summary>
        /// The text rendered for this entry.
        /// </summary>
        string _text;

        /// <summary>
        /// Tracks a fading selection effect on the entry.
        /// </summary>
        /// <remarks>
        /// The entries transition out of the selection effect when they are deselected.
        /// </remarks>
        float _selectionFade;

        /// <summary>
        /// The position at which the entry is drawn. This is set by the MenuScreen
        /// each frame in Update.
        /// </summary>
        Vector2 _position;

        #endregion

        #region Properties


        /// <summary>
        /// Gets or sets the text of this menu entry.
        /// </summary>
        public string Text
        {
            get { return _text; }
            set { _text = value; }
        }


        /// <summary>
        /// Gets or sets the position at which to draw this menu entry.
        /// </summary>
        public Vector2 Position
        {
            get { return _position; }
            set { _position = value; }
        }


        /// <summary>
        /// Gets or sets the size of the text, for menus with more entries than fit at full size (1).
        /// </summary>
        public float Scale { get; set; } = 1;


        /// <summary>
        /// Gets or sets every text the entry can show, for one that goes through a list.
        /// With more than one, it has arrows to go through them (#223).
        /// </summary>
        public IReadOnlyList<string> Choices { get; set; } = Array.Empty<string>();


        /// <summary>
        /// Whether the entry has an arrow on each side, to click for the previous and the next choice.
        /// </summary>
        public bool HasArrows => Choices.Count > 1;


        /// <summary>
        /// Which of the arrows shows as pressed.
        /// </summary>
        public ArrowFlash ArrowFlash { get; } = new ArrowFlash();


        #endregion

		#region Events


		/// <summary>
		/// Event raised when the menu entry is selected.
		/// </summary>
		public event EventHandler<PlayerIndexEventArgs> Selected;
		public event EventHandler<PlayerIndexEventArgs> Focus;
		public event EventHandler<PlayerIndexEventArgs> Unfocus;


        /// <summary>
        /// Method for raising the Selected event.
		/// </summary>
		protected internal virtual void OnSelectEntry(PlayerIndex playerIndex)
		{
			if (Selected != null)
				Selected(this, new PlayerIndexEventArgs(playerIndex));
		}
		protected internal virtual void OnFocusEntry(PlayerIndex playerIndex)
		{
			if (Focus != null)
				Focus(this, new PlayerIndexEventArgs(playerIndex));
		}
		protected internal virtual void OnUnfocusEntry(PlayerIndex playerIndex)
		{
			if (Unfocus != null)
				Unfocus(this, new PlayerIndexEventArgs(playerIndex));
		}


        #endregion

        #region Initialization


        /// <summary>
        /// Constructs a new menu entry with the specified text.
        /// </summary>
        public MenuEntry(string text)
        {
            _text = text;
        }


        #endregion

        #region Update and Draw


        /// <summary>
        /// Updates the menu entry.
        /// </summary>
        public virtual void Update(MenuScreen screen, bool isSelected, GameTime gameTime)
        {
	        // there is no such thing as a selected item on Windows Phone, so we always
            // force isSelected to be false
#if WINDOWS_PHONE
            isSelected = false;
#endif

            // When the menu selection changes, entries gradually fade between
            // their selected and deselected appearance, rather than instantly
            // popping to the new state.
            var fadeSpeed = (float)gameTime.ElapsedGameTime.TotalSeconds * 4;

	        _selectionFade = isSelected
						  ? Math.Min(_selectionFade + fadeSpeed, 1)
						  : Math.Max(_selectionFade - fadeSpeed, 0);

			ArrowFlash.Update(gameTime.ElapsedGameTime);
        }


	    /// <summary>
        /// Draws the menu entry. This can be overridden to customize the appearance.
        /// </summary>
        public virtual void Draw(MenuScreen screen, bool isSelected, GameTime gameTime)
        {
            // there is no such thing as a selected item on Windows Phone, so we always
            // force isSelected to be false
#if WINDOWS_PHONE
            isSelected = false;
#endif

            // Draw the selected entry in yellow, otherwise white.
            var color = isSelected ? Color.Yellow : Color.White;

            // Pulsate the size of the selected menu entry.
            var time = gameTime.TotalGameTime.TotalSeconds;
            var pulsate = (float)Math.Sin(time * 6) + 1;
			var scale = 1 + pulsate * 0.05f * _selectionFade;

            // Modify the alpha to fade text out during transitions.
            color *= screen.TransitionAlpha;

            // Draw text, centered on the middle of each line.
            var screenManager = screen.ScreenManager;
            var spriteBatch = screenManager.SpriteBatch;
            var font = screenManager.Font;

            var origin = new Vector2(0, font.LineSpacing / 2f);

			spriteBatch.DrawString(font, _text, _position - new Vector2(GetWidth(screen) * (scale - 1) / 2f, 0), color, 0,
                                   origin, scale * Scale, SpriteEffects.None, 0);
        }


        /// <summary>
        /// Queries how much space this menu entry requires.
        /// </summary>
        public virtual int GetHeight(MenuScreen screen)
        {
            return (int)(screen.ScreenManager.Font.LineSpacing * Scale);
        }


        /// <summary>
        /// Queries how wide the entry is, used for centering on the screen.
        /// </summary>
        public virtual int GetWidth(MenuScreen screen)
        {
            return GetWidth(screen, Text);
        }


        /// <summary>
        /// Queries how wide the longest of the <see cref="Choices"/> is.
        /// </summary>
        public int GetWidestChoice(MenuScreen screen)
        {
            return Choices.Max(text => GetWidth(screen, text));
        }


        private int GetWidth(MenuScreen screen, string text)
        {
            return (int)(screen.ScreenManager.Font.MeasureString(text).X * Scale);
        }


        #endregion
    }
}
