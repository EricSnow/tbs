using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TBS.UI.Input;
using TBS.UI.Layout;
using TBS.UI.Rendering;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
    /// <summary>
    /// Base class for screens that contain a menu of options. The user can
    /// move up and down to select an entry, or cancel to back out of the screen.
    /// </summary>
    internal abstract class MenuScreen : GameScreen
    {
        #region Fields

        /// <summary>The middle of the first entry, from the top of the screen.</summary>
        private protected const int FirstEntryY = 175;

        readonly List<MenuEntry> _menuEntries = new List<MenuEntry>();
        int _selectedEntry;
		readonly string _menuTitle;
		readonly MenuPointer _pointer = new MenuPointer();
		ArtLibrary _art;
		Sprite _arrow; // pointing right, normal then pressed; only on menus with an entry that has arrows

        #endregion

        #region Properties


        /// <summary>
        /// Gets the list of menu entries, so derived classes can add
        /// or change the menu contents.
        /// </summary>
        protected IList<MenuEntry> MenuEntries
        {
            get { return _menuEntries; }
        }


        #endregion

        #region Initialization


        /// <summary>
        /// Constructor.
        /// </summary>
        protected MenuScreen(string menuTitle)
        {
            _menuTitle = menuTitle;

            TransitionOnTime = TimeSpan.FromSeconds(0.5);
            TransitionOffTime = TimeSpan.FromSeconds(0.5);
        }


	    protected void AddMenuEntry(MenuEntry e)
	    {
		    MenuEntries.Add(e);
			if (MenuEntries.Count == 1)
				OnFocusEntry(0, 0);
	    }


		/// <summary>
		/// Loads the arrows' picture, on menus that need it (#223).
		/// </summary>
		public override void LoadContent()
		{
			if (!_menuEntries.Any(e => e.HasArrows))
				return;
			_art ??= ((TbsGame)ScreenManager.Game).CreateArtLibrary();
			_arrow = _art.Sprite("Menu/Arrow");
		}


		public override void UnloadContent()
		{
			_art?.Dispose();
		}


		/// <summary>
		/// Loads the arrows in the new skin, then lets go of the old ones.
		/// </summary>
		public override void ReloadArt()
		{
			var old = _art;
			_art = null;
			LoadContent();
			old?.Dispose();
		}


        #endregion

        #region Handle Input


        /// <summary>
        /// Responds to user input, changing the selected entry and accepting
        /// or cancelling the menu.
        /// </summary>
        public override void HandleInput(InputState input)
		{
			PlayerIndex playerIndex;

            // Move to the previous menu entry?
            if (input.IsMenuUp(ControllingPlayer))
			{
				OnUnfocusEntry(_selectedEntry, 0);
                _selectedEntry--;

                if (_selectedEntry < 0)
                    _selectedEntry = _menuEntries.Count - 1;

				OnFocusEntry(_selectedEntry, 0);
            }

            // Move to the next menu entry?
            if (input.IsMenuDown(ControllingPlayer))
			{
				OnUnfocusEntry(_selectedEntry, 0);
                _selectedEntry++;

                if (_selectedEntry >= _menuEntries.Count)
                    _selectedEntry = 0;

				OnFocusEntry(_selectedEntry, 0);
            }

            // Change the selected entry's value?
            if (input.IsMenuLeft(ControllingPlayer))
                ChangeEntry(_selectedEntry, -1);
            else if (input.IsMenuRight(ControllingPlayer))
                ChangeEntry(_selectedEntry, 1);

            // Accept or cancel the menu? We pass in our ControllingPlayer, which may
            // either be null (to accept input from any player) or a specific index.
            // If we pass a null controlling player, the InputState helper returns to
            // us which player actually provided the input. We pass that through to
            // OnSelectEntry and OnCancel, so they can tell which player triggered them.
            if (input.IsMenuSelect(ControllingPlayer, out playerIndex))
            {
                OnSelectEntry(_selectedEntry, playerIndex);
            }
            else if (input.IsMenuCancel(ControllingPlayer, out playerIndex))
            {
                OnCancel(playerIndex);
            }
            else
            {
                HandleMouse();
            }
        }


		/// <summary>
		/// Moving the mouse over an entry selects it, and a left click chooses it, as
		/// Enter does (#24), or goes through its list when it is on one of the entry's
		/// arrows (#223). Ignored while the menu slides in or out, when the entries
		/// aren't where they are drawn.
		/// </summary>
		void HandleMouse()
		{
			if (ScreenState != ScreenState.Active || _menuEntries.Count == 0)
				return;
			var mouse = MouseTracker.Get();
			var targets = MenuTarget.All(_menuEntries.Select(BoundsOf), ArrowTargets());
			var bounds = targets.Select(t => t.Bounds).ToList();

			var hover = _pointer.Hover(mouse.Position, bounds);
			if (hover.HasValue)
				SelectEntry(targets[hover.Value].Entry);

			if (mouse.Clicked(MouseButton.Left))
			{
				var clicked = MenuPointer.IndexAt(mouse.Position, bounds);
				if (clicked >= 0)
				{
					var target = targets[clicked];
					SelectEntry(target.Entry);
					if (target.Step == 0)
						OnSelectEntry(target.Entry, ControllingPlayer ?? PlayerIndex.One);
					else
						ChangeEntry(target.Entry, target.Step);
				}
			}
		}


		Rectangle BoundsOf(MenuEntry entry) =>
			MenuPointer.EntryBounds(entry.Position, entry.GetWidth(this), entry.GetHeight(this));


		/// <summary>The arrows beside the entries that have them, and where they are.</summary>
		IEnumerable<MenuTarget> ArrowTargets()
		{
			if (_arrow == null)
				yield break;
			for (var i = 0; i < _menuEntries.Count; ++i)
			{
				var entry = _menuEntries[i];
				if (!entry.HasArrows)
					continue;
				foreach (var step in new[] { -1, 1 })
					yield return new MenuTarget(
						EntryArrows.Bounds(BoundsOf(entry), entry.GetWidestChoice(this), new Point(_arrow.Width, _arrow.Height),
							ScreenManager.GraphicsDevice.Viewport.Width, step),
						i, step);
			}
		}


		/// <summary>Changes an entry's value, and shows its arrow on that side as pressed.</summary>
		void ChangeEntry(int entryIndex, int step)
		{
			_menuEntries[entryIndex].ArrowFlash.Press(step);
			OnChangeEntry(entryIndex, step);
		}


		/// <summary>Moves the highlight to an entry.</summary>
		private protected void SelectEntry(int index)
		{
			if (index == _selectedEntry)
				return;
			OnUnfocusEntry(_selectedEntry, 0);
			_selectedEntry = index;
			OnFocusEntry(_selectedEntry, 0);
		}


        /// <summary>
        /// Handler for when the user has chosen a menu entry.
		/// </summary>
		protected virtual void OnSelectEntry(int entryIndex, PlayerIndex playerIndex)
		{
			// Choosing an entry with a list goes on to the next choice, as its right arrow does.
			if (_menuEntries[entryIndex].HasArrows)
				_menuEntries[entryIndex].ArrowFlash.Press(1);
			_menuEntries[entryIndex].OnSelectEntry(playerIndex);
		}
		/// <summary>
		/// Handler for Left (step -1) and Right (step +1) on an entry, for entries
		/// with a value such as a size or a colour. Does nothing by default.
		/// </summary>
		protected virtual void OnChangeEntry(int entryIndex, int step)
		{
		}

		protected virtual void OnFocusEntry(int entryIndex, PlayerIndex playerIndex)
		{
			_menuEntries[entryIndex].OnFocusEntry(playerIndex);
		}
		protected virtual void OnUnfocusEntry(int entryIndex, PlayerIndex playerIndex)
		{
			_menuEntries[entryIndex].OnUnfocusEntry(playerIndex);
		}


        /// <summary>
        /// Handler for when the user has cancelled the menu.
        /// </summary>
        protected virtual void OnCancel(PlayerIndex playerIndex)
        {
            ExitScreen();
        }


        /// <summary>
        /// Helper overload makes it easy to use OnCancel as a MenuEntry event handler.
        /// </summary>
        protected void OnCancel(object sender, PlayerIndexEventArgs e)
        {
            OnCancel(e.PlayerIndex);
        }


        #endregion

        #region Update and Draw


        /// <summary>
        /// Allows the screen the chance to position the menu entries. By default
        /// all menu entries are lined up in a vertical list, centered on the screen.
        /// </summary>
        protected virtual void UpdateMenuEntryLocations()
        {
            // Make the menu slide into place during transitions, using a
            // power curve to make things look more interesting (this makes
            // the movement slow down as it nears the end).
            var transitionOffset = (float)Math.Pow(TransitionPosition, 2);

            // each X value is generated per entry
            var position = new Vector2(0f, FirstEntryY);

            // update each menu entry's location in turn
            foreach (var menuEntry in _menuEntries)
            {
	            // each entry is to be centered horizontally
	            position.X = ScreenManager.GraphicsDevice.Viewport.Width / 2 - menuEntry.GetWidth(this) / 2;

	            if (ScreenState == ScreenState.TransitionOn)
		            position.X -= transitionOffset * 256;
	            else
		            position.X += transitionOffset * 512;

	            // set the entry's position
	            menuEntry.Position = position;

	            // move down for the next entry the size of this entry
	            position.Y += menuEntry.GetHeight(this);
            }
        }


        /// <summary>
        /// Updates the menu.
        /// </summary>
        public override void Update(GameTime gameTime, bool otherScreenHasFocus,
                                                       bool coveredByOtherScreen)
        {
            base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);

            // Update each nested MenuEntry object.
            for (var i = 0; i < _menuEntries.Count; i++)
				_menuEntries[i].Update(this, IsActive && i == _selectedEntry, gameTime);
        }


        /// <summary>
        /// Draws the menu.
        /// </summary>
        public override void Draw(GameTime gameTime)
        {
            // make sure our entries are in the right place before we draw them
            UpdateMenuEntryLocations();

            var graphics = ScreenManager.GraphicsDevice;
            var spriteBatch = ScreenManager.SpriteBatch;
            var font = ScreenManager.Font;

            spriteBatch.Begin();

            // Draw each menu entry in turn.
            for (var i = 0; i < _menuEntries.Count; i++)
            {
                var menuEntry = _menuEntries[i];
				var isSelected = IsActive && (i == _selectedEntry);

                menuEntry.Draw(this, isSelected, gameTime);
            }

            foreach (var arrow in ArrowTargets())
                _arrow.Draw(spriteBatch, 0, arrow.Bounds.Location.ToVector2(),
                    _menuEntries[arrow.Entry].ArrowFlash.IsPressed(arrow.Step) ? 1 : 0,
                    Color.White * TransitionAlpha,
                    arrow.Step < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);

            // Make the menu slide into place during transitions, using a
            // power curve to make things look more interesting (this makes
            // the movement slow down as it nears the end).
            var transitionOffset = (float)Math.Pow(TransitionPosition, 2);

            // Draw the menu title centered on the screen
            var titlePosition = new Vector2(graphics.Viewport.Width / 2f, 80);
            var titleOrigin = font.MeasureString(_menuTitle) / 2;
            var titleColor = new Color(192, 192, 192) * TransitionAlpha;
            const float titleScale = 1.25f;

            titlePosition.Y -= transitionOffset * 100;

            spriteBatch.DrawString(font, _menuTitle, titlePosition, titleColor, 0,
                                   titleOrigin, titleScale, SpriteEffects.None, 0);

            spriteBatch.End();
        }


        #endregion
    }
}
