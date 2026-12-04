using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TBS.ScreenManager;

namespace TBS.Screens
{
    class MapEditorScreen : GameScreen
    {
        ContentManager _content;
		float _pauseAlpha;

		private const int CameraSpeed = 5;
		private readonly Vector2 _nullCursor;

		private Sprite _cursor, _move, _attack;
	    private int _gridWidth, _gridHeight;
		private readonly Terrain[] _terrains;
		private readonly Dictionary<string, Sprite> _texturesBuildings = new Dictionary<string, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsSmall = new Dictionary<string, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsPreview = new Dictionary<string, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsBig = new Dictionary<string, Sprite>();
		private Texture2D _backgroundTexture;
		private SpriteFont _font, _fontDebug, _fontPopup;
	    private Sprite _fontLife, _capturing;
		private Vector2 _cursorPos;
	    private readonly int _mapHeight, _mapWidth;

		private Sprite _popupLeft, _popupMid, _popupRight, _popupLeftOn, _popupMidOn, _popupRightOn;

	    private BoardView _view;
	    private BoardRenderer _renderer;
		private UnitSheets _unitSheets;
		private readonly Player[] _players;
		private readonly Terrain[,] _mapTerrains;
		private readonly Building[,] _mapBuildings;
	    private readonly List<Unit> _units;

		private bool _showContextMenu;
	    private string _contextMenuContext;
	    private string[] _contextMenus;
		private Vector2 _contextMenuAnchor;  // world position the context menu was opened at
	    private int _contextMaxWidth;

	    public MapEditorScreen(string mapName)
        {
		    TransitionOnTime = TimeSpan.FromSeconds(1.5);
			TransitionOffTime = TimeSpan.FromSeconds(0.5);

			UnitCreator.Initialize();

			_nullCursor = new Vector2(-1, -1);
			_terrains = GameData.CreateTerrains();

			// Load map data from TXT file
			var map = new MapStore().Load(mapName, _terrains, (index, version) => new Player(index + 1, version));
			_mapWidth = map.Width;
			_mapHeight = map.Height;
			_players = map.Players;
			_mapTerrains = map.Terrains;
			_mapBuildings = map.Buildings;
			_units = map.Units;
        }

        /// <summary>
        /// Load graphics content for the game.
        /// </summary>
        public override void LoadContent()
        {
            if (_content == null)
				_content = new ContentManager(ScreenManager.Game.Services, "Content");

			_backgroundTexture = _content.Load<Texture2D>("Menu/Background");
			_cursor = new Sprite(_content.Load<Texture2D>("Terrains/Medium/Cursor"), 1, 2);
			_move = new Sprite(_content.Load<Texture2D>("Terrains/Medium/Move"));
			_attack = new Sprite(_content.Load<Texture2D>("Terrains/Medium/Attack"));
			_capturing = new Sprite(_content.Load<Texture2D>("Capturing"));

			GameData.LoadTerrainTextures(_terrains, _content);
			_gridWidth = _terrains[0].Texture.Texture.Width;
			_gridHeight = _terrains[0].Texture.Texture.Height;

			_texturesBuildings.Add("Headquarter", new Sprite(_content.Load<Texture2D>("Buildings/Headquarter"), 6, 4));
			_texturesBuildings.Add("City", new Sprite(_content.Load<Texture2D>("Buildings/City"), 6, 4));
			_texturesBuildings.Add("Factory", new Sprite(_content.Load<Texture2D>("Buildings/Factory"), 6, 4));
			_texturesBuildings.Add("Port", new Sprite(_content.Load<Texture2D>("Buildings/Port"), 6, 4));
			_texturesBuildings.Add("Airport", new Sprite(_content.Load<Texture2D>("Buildings/Airport"), 6, 4));

			_unitSheets = new UnitSheets(ScreenManager.GraphicsDevice);
			foreach (var u in GameData.UnitSpriteNames)
			{
				// Unit sheets have colours 1 and 2; add the other player colours (see UnitColours).
				_texturesUnitsPreview.Add(u.Key, new Sprite(_unitSheets.WithAllColours(_content.Load<Texture2D>("Units/Preview/" + u.Value), 1), UnitColours.Count, 3, 400));
				_texturesUnitsBig.Add(u.Key, new Sprite(_unitSheets.WithAllColours(_content.Load<Texture2D>("Units/Big/" + u.Value), 3), 3 * UnitColours.Count, 3, 200));
			}

			_font = _content.Load<SpriteFont>("Fonts/Game");
			_fontDebug = _content.Load<SpriteFont>("Fonts/Debug");
			_fontPopup = _content.Load<SpriteFont>("Fonts/Popup");
			_fontLife = new Sprite(_content.Load<Texture2D>("Fonts/Life"), 12);

			_popupLeft = new Sprite(_content.Load<Texture2D>("Popup/Left"));
			_popupLeftOn = new Sprite(_content.Load<Texture2D>("Popup/LeftOn"));
			_popupMid = new Sprite(_content.Load<Texture2D>("Popup/Mid"));
			_popupMidOn = new Sprite(_content.Load<Texture2D>("Popup/MidOn"));
			_popupRight = new Sprite(_content.Load<Texture2D>("Popup/Right"));
			_popupRightOn = new Sprite(_content.Load<Texture2D>("Popup/RightOn"));

			// The map fills the window (see FitView).
			_renderer = new BoardRenderer(ScreenManager.GraphicsDevice);
			_view = new BoardView(BoardRenderer.WorldFor(_mapWidth, _mapHeight, new Point(_gridWidth, _gridHeight),
				_terrains.Select(t => t.Texture)
					.Concat(_texturesBuildings.Values)
					.Concat(_texturesUnitsPreview.Values)));
			FitView();

			GC.Collect();
            ScreenManager.Game.ResetElapsedTime();
        }

        /// <summary>
        /// Unload graphics content used by the game.
        /// </summary>
        public override void UnloadContent()
        {
			_renderer?.Dispose();
			_unitSheets?.Dispose();
            _content.Unload();
        }

	    /// <summary>
	    /// Updates the state of the game. This method checks the GameScreen.IsActive
	    /// property, so the game will stop updating when the pause menu is active,
	    /// or if you tab away to a different application.
	    /// </summary>
	    public override void Update(GameTime gameTime, bool otherScreenHasFocus,
		    bool coveredByOtherScreen)
	    {
		    base.Update(gameTime, otherScreenHasFocus, false);

		    // Gradually fade in or out depending on whether we are covered by the pause screen.
		    _pauseAlpha = coveredByOtherScreen
			    ? Math.Min(_pauseAlpha + 1f / 32, 1)
			    : Math.Max(_pauseAlpha - 1f / 32, 0);

		    if (!IsActive)
			    return;

			// The window may have been resized.
			FitView();

			// Update textures for animations
			foreach (var terrain in _terrains)
				terrain.Texture.Update(gameTime);
			foreach (var sprite in _texturesBuildings.Values
				.Concat(_texturesUnitsBig.Values)
				.Concat(_texturesUnitsPreview.Values)
				.Concat(_texturesUnitsSmall.Values))
				sprite.Update(gameTime);
			_cursor.Update(gameTime);

		    // Context menu
		    var oldShow = _showContextMenu;
		    var noSelect = false;
		    if (_showContextMenu && Souris.Get().Clicked(MouseButton.Left))
		    {
				var rect = ContextMenuHitBox();
			    if (rect.Contains(Souris.Get().Position))
			    {
				    var index = (int)Math.Floor((double)(Souris.Get().Y - rect.Y) / 16f);
					var selected = _contextMenus[index];
			    }
				_showContextMenu = false;
			    noSelect = true;
		    }

			// Update cursor position
	        if (!_showContextMenu)
	        {
		        var tile = _view.TileAt(Souris.Get().Position, new Point(_gridWidth, _gridHeight), new Point(_mapWidth, _mapHeight));
		        _cursorPos = tile.HasValue ? tile.Value.ToVector2() : _nullCursor;
	        }

		    // Mouse click
			if (Souris.Get().Clicked(MouseButton.Left) && _cursorPos != _nullCursor && !noSelect)
	        {
				var unitUnder = _units.FirstOrDefault(t =>
					Math.Abs(t.Position.X - _cursorPos.X) < 0.1
					&& Math.Abs(t.Position.Y - _cursorPos.Y) < 0.1);
				var buildingUnder = _mapBuildings[(int)_cursorPos.Y, (int)_cursorPos.X];
	        }
        }


        /// <summary>
        /// Lets the game respond to player input. Unlike the Update method,
        /// this will only be called when the gameplay screen is active.
        /// </summary>
        public override void HandleInput(InputState input)
        {
            if (input == null)
                throw new ArgumentNullException("input");

            // Look up inputs for the active player profile.
            var playerIndex = ControllingPlayer != null ? (int)ControllingPlayer.Value : 0;
            var gamePadState = input.CurrentGamePadStates[playerIndex];

            // The game pauses either if the user presses the pause button, or if
            // they unplug the active gamepad. This requires us to keep track of
            // whether a gamepad was ever plugged in, because we don't want to pause
            // on PC if they are playing with a keyboard and have no gamepad at all!
            var gamePadDisconnected = !gamePadState.IsConnected
				&& input.GamePadWasConnected[playerIndex];

            if (input.IsPauseGame(ControllingPlayer) || gamePadDisconnected)
                ScreenManager.AddScreen(new PauseMenuScreen(), ControllingPlayer);
            else
            {
				// Camera movement
				var movement = Vector2.Zero;
				movement.X += gamePadState.ThumbSticks.Left.X;
				movement.Y += gamePadState.ThumbSticks.Left.Y;
				if (Clavier.Get().Pressed(Keys.Left))
					movement.X--;
				if (Clavier.Get().Pressed(Keys.Right))
					movement.X++;
				if (Clavier.Get().Pressed(Keys.Up))
					movement.Y--;
				if (Clavier.Get().Pressed(Keys.Down))
					movement.Y++;
				// Only scrolls when the map is too big to show whole.
				_view.Scroll(movement * CameraSpeed);
            }
        }


        /// <summary>
        /// Draws the editor: the map, scaled to fill the window.
        /// </summary>
        public override void Draw(GameTime gameTime)
        {
			var graphics = ScreenManager.GraphicsDevice;
			var spriteBatch = ScreenManager.SpriteBatch;
			FitView();

			// The map, in world pixels
			_renderer.Begin(spriteBatch, _view);

			BoardRenderer.DrawTerrain(spriteBatch, _terrains, _mapTerrains, _mapBuildings, _gridWidth, _gridHeight);
			BoardRenderer.DrawBuildings(spriteBatch, _mapBuildings, _texturesBuildings, _capturing, _gridWidth, _gridHeight);

	        // Draw units
	        foreach (var u in _units)
				_texturesUnitsPreview[u.Type].Draw(
					spriteBatch,
					u.Position.Y / 100f + 0.106f,
					_gridWidth * u.Position,
					u.Player.Version - 1,
					Color.White,
					u.Player.Number == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);

			// Cursor
			if (_cursorPos != _nullCursor)
				_cursor.Draw(spriteBatch, 0.899f, _cursorPos * _gridWidth);

			_renderer.End(spriteBatch);

			// The window: background, the map, and menus at screen size
			graphics.Clear(ClearOptions.Target, Color.CornflowerBlue, 0, 0);
			spriteBatch.Begin(SpriteSortMode.FrontToBack, BlendState.AlphaBlend, SamplerState.LinearClamp);

			spriteBatch.Draw(_backgroundTexture, new Rectangle(0, 0, graphics.Viewport.Width, graphics.Viewport.Height), Color.White);
			_renderer.Present(spriteBatch, _view, 0.05f);

			// Context menu (popup)
	        if (_showContextMenu)
			{
				var pos = ContextMenuPosition();
				for (var i = 0; i < _contextMenus.Length; ++i)
				{
					var on = new Rectangle(pos.X + 2, pos.Y + 2 + 16 * i, _contextMaxWidth + 2 + _popupLeft.Width + _popupRight.Width, 16).Contains(Souris.Get().Position);
					var dec = on ? 0.001f : 0;
					(on ? _popupLeftOn : _popupLeft).Draw(spriteBatch, 0.94f + dec, new Vector2(pos.X, pos.Y + 16 * i));
					for (var j = 0; j < _contextMaxWidth + 2; ++j)
						(on ? _popupMidOn : _popupMid).Draw(spriteBatch, 0.94f + dec, new Vector2(pos.X + j + _popupLeft.Width, pos.Y + 16 * i));
					(on ? _popupRightOn : _popupRight).Draw(spriteBatch, 0.94f + dec, new Vector2(pos.X + _contextMaxWidth + 2 + _popupLeft.Width, pos.Y + 16 * i));
					spriteBatch.DrawString(_fontPopup, _contextMenus[i], new Vector2(pos.X + 9, pos.Y + 16 * i + 3), Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.95f);
					spriteBatch.DrawString(_fontPopup, _contextMenus[i], new Vector2(pos.X + 8, pos.Y + 16 * i + 2), Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.96f);
				}
	        }

			spriteBatch.End();

            // If the game is transitioning on or off, fade it out to black.
            if (TransitionPosition > 0 || _pauseAlpha > 0)
				ScreenManager.FadeBackBufferToBlack(MathHelper.Lerp(1f - TransitionAlpha, 1f, _pauseAlpha / 2));
        }

		/// <summary>Fits the map into the window. The editor has no HUD bars yet.</summary>
		private void FitView()
		{
			var viewport = ScreenManager.GraphicsDevice.Viewport;
			_view.Fit(HudLayout.MapArea(viewport.Bounds, 0, 0));
		}

		/// <summary>Top-left of the context menu on screen, kept inside the window.</summary>
		private Point ContextMenuPosition()
		{
			var size = new Point(_contextMaxWidth + 2 + _popupLeft.Width + _popupRight.Width + 2, 16 * _contextMenus.Length + 2);
			return BoardView.KeepInside(_view.WorldToScreen(_contextMenuAnchor).ToPoint(), size, ScreenManager.GraphicsDevice.Viewport.Bounds);
		}

		/// <summary>The clickable part of the context menu, one 16-pixel row per entry.</summary>
		private Rectangle ContextMenuHitBox()
		{
			var pos = ContextMenuPosition();
			return new Rectangle(pos.X + 2, pos.Y + 2, _contextMaxWidth + 2 + _popupLeft.Width + _popupRight.Width, 16 * _contextMenus.Length);
		}

		private void SetContextMenu(string context, params string[] menus)
		{
			_contextMenuContext = context;
			_contextMenus = menus;
			_showContextMenu = true;
			_contextMenuAnchor = _view.ScreenToWorld(Souris.Get().Position);

			_contextMaxWidth = 0;
			foreach (var m in menus)
			{
				var len = (int)_fontPopup.MeasureString(m).X;
				if (len > _contextMaxWidth)
					_contextMaxWidth = len;
			}
		}
    }
}
