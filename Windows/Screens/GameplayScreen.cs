using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TBS.ScreenManager;
using TBS.Localization;

namespace TBS.Screens
{
    /// <summary>
    /// This screen implements the actual game logic. It is just a
    /// placeholder to get the idea across: you'll probably want to
    /// put some more interesting gameplay in here!
    /// </summary>
    class GameplayScreen : GameScreen
    {
        ContentManager _content;
		float _pauseAlpha;

		private const int CameraSpeed = 5;
		private readonly Vector2 _nullCursor;
	    private bool _isAnimating;

	    private Sprite _cursor, _move, _attack;
	    private int _gridWidth, _gridHeight;
		private readonly Terrain[] _terrains;
		private readonly Dictionary<string, Sprite> _texturesBuildings = new Dictionary<string, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsSmall = new Dictionary<string, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsPreview = new Dictionary<string, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsBig = new Dictionary<string, Sprite>();
		private Texture2D _backgroundTexture;
		private SpriteFont _font, _fontDebug, _fontPopup;
	    private Sprite _fontLife, _capturing, _star;
		private Vector2 _cursorPos;
		private readonly GameSession _session;
		private bool _gameOverShown;

		private Sprite _popupLeft, _popupMid, _popupRight, _popupLeftOn, _popupMidOn, _popupRightOn;

	    private Vector2 _camera;
		private int[,] _availableAttacksOther;
	    private Unit _attacksShowing;

		private bool _showContextMenu;
	    private string _contextMenuContext;
	    private string[] _contextMenus;      // entry IDs (GameSession.Action* constants or unit types)
	    private string[] _contextMenuLabels; // localized text shown for each entry
		private Point _contextMenuPos;
	    private int _contextMaxWidth;

		private readonly DebugOverlay _overlay;
		private readonly Dictionary<Color, Texture2D> _colors = new Dictionary<Color, Texture2D>();

	    public GameplayScreen(string mapName)
        {
		    TransitionOnTime = TimeSpan.FromSeconds(1.5);
			TransitionOffTime = TimeSpan.FromSeconds(0.5);

			UnitCreator.Initialize();

			_nullCursor = new Vector2(-1, -1);
			_terrains = GameData.CreateTerrains();

			// Load the map. Player 1 is human, the others are AI.
			var map = new MapStore().Load(mapName, _terrains, (index, version) => index == 0
				? new Player(index + 1, version)
				: new PlayerAI(index + 1, version));
			_session = new GameSession(map);
			_availableAttacksOther = new int[_session.Height, _session.Width];
			_camera = new Vector2(-50, -80);
			_overlay = DebugOverlay.FromSettings(new Settings.SettingsManager().Load<Settings.GeneralSettings>());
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

			foreach (var u in GameData.UnitSpriteNames)
			{
				_texturesUnitsSmall.Add(u.Key, new Sprite(_content.Load<Texture2D>("Units/Small/" + u.Value), 6, 3, 200));
				_texturesUnitsPreview.Add(u.Key, new Sprite(_content.Load<Texture2D>("Units/Preview/" + u.Value), 2, 3, 400));
				_texturesUnitsBig.Add(u.Key, new Sprite(_content.Load<Texture2D>("Units/Big/" + u.Value), 6, 3, 200));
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
			_star = new Sprite(_content.Load<Texture2D>("Star"), 2);

			GC.Collect();
            ScreenManager.Game.ResetElapsedTime();
        }

        /// <summary>
        /// Unload graphics content used by the game.
        /// </summary>
        public override void UnloadContent()
        {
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

		    // Frame rate counter
		    _overlay.Update(gameTime.ElapsedGameTime);

			// Update textures for animations
			foreach (var terrain in _terrains)
				terrain.Texture.Update(gameTime);
			foreach (var sprite in _texturesBuildings.Values
				.Concat(_texturesUnitsBig.Values)
				.Concat(_texturesUnitsPreview.Values)
				.Concat(_texturesUnitsSmall.Values))
				sprite.Update(gameTime);
			_cursor.Update(gameTime);

			// Update moving animations
			if (_session.Units.Any(u => u.UpdateAnimation(gameTime)))
			{
				_isAnimating = false;
				return;
			}
		    if (_isAnimating)
			    return;

			// Once the last move has finished animating, show who won.
			if (_session.CheckForGameOver())
			{
				if (!_gameOverShown)
				{
					_gameOverShown = true;
					_showContextMenu = false;
					ScreenManager.AddScreen(new GameOverScreen(_session.GameOverMessage), ControllingPlayer);
				}
				return;
			}

		    // Context menu
		    var oldShow = _showContextMenu;
		    var noSelect = false;
		    if (_showContextMenu && Souris.Get().Clicked(MouseButton.Left))
		    {
				var rect = new Rectangle(_contextMenuPos.X + 2 - (int)_camera.X, _contextMenuPos.Y + 2 - (int)_camera.Y, _contextMaxWidth + 2 + _popupLeft.Width + _popupRight.Width, 16 * _contextMenus.Length);
			    if (rect.Contains(Souris.Get().Position))
			    {
				    var index = (int)Math.Floor((double)(Souris.Get().Y - rect.Y) / 16f);
					var selected = _contextMenus[index];
					if (selected == GameSession.ActionMove && _contextMenuContext != GameSession.ContextBuild)
					{
						// Slide the unit from where it is now to the new tile
						var unit = _session.SelectedUnit;
						var texture = _texturesUnitsBig[unit.Type];
						unit.Animate(_gridWidth * unit.Position - _camera - new Vector2(
							(int)Math.Floor((double)(_gridWidth + texture.Width) / 2) - _gridWidth,
							texture.Height - _gridHeight), 1000);
						_isAnimating = true;
					}
					_session.Execute(_contextMenuContext, selected, _cursorPos);
			    }
				_showContextMenu = false;
			    noSelect = true;
		    }

			// Update cursor position
	        if (!_showContextMenu)
	        {
		        var curPos = new Vector2((int)((Souris.Get().X + _camera.X) / _gridWidth), (int)((Souris.Get().Y + _camera.Y) / _gridHeight));
		        _cursorPos = Souris.Get().X + _camera.X >= 0 && Souris.Get().Y + _camera.Y >= 0
		                     && curPos.X < _session.Width && curPos.Y < _session.Height
						   ? curPos
						   : _nullCursor;
	        }

			// Right click: show a unit's attack range while held, or deselect
		    if (_attacksShowing != null && !Souris.Get().Pressed(MouseButton.Right))
			{
				_availableAttacksOther = new int[_session.Height, _session.Width];
				_attacksShowing = null;
		    }
		    else if (Souris.Get().Clicked(MouseButton.Right))
		    {
			    if (_showContextMenu)
				    _showContextMenu = false;
			    else
				{
					var unitUnder = _session.UnitAt(_cursorPos);
					if (unitUnder != null)
					{
						_attacksShowing = unitUnder;
						_availableAttacksOther = _session.ComputeAttacks(unitUnder, false);
					}
					else
						_session.ClearSelection();
				}
		    }

			// Possible path to mouse
			if (_cursorPos != _nullCursor)
				_session.UpdateMovePath(_cursorPos);

		    // Mouse click
			if (Souris.Get().Clicked(MouseButton.Left) && _cursorPos != _nullCursor && !noSelect)
	        {
				var unitUnder = _session.UnitAt(_cursorPos);
				var selectedUnit = _session.SelectedUnit;
		        if (_session.CanSelect(unitUnder))
			        _session.Select(unitUnder);
				else if (!oldShow && selectedUnit != null && !selectedUnit.Moved
					&& (_session.AvailableMoves[(int)_cursorPos.Y, (int)_cursorPos.X] || _session.AvailableAttacks[(int)_cursorPos.Y, (int)_cursorPos.X] == 2))
				{
					var menu = _session.MenuForSelectedUnit(_cursorPos);
					if (menu != null)
						ShowContextMenu(menu);
				}
				else if (!oldShow && !_showContextMenu
					&& (unitUnder == null || unitUnder.Moved || unitUnder.Player.Number != _session.CurrentPlayerNumber))
				{
					var menu = _session.MenuForTile(_cursorPos);
					if (menu != null)
						ShowContextMenu(menu);
				}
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
				// F3 / F4: show or hide the frame rate and debug information
				_overlay.HandleInput(Clavier.Get(), new Settings.SettingsManager());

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
				_camera += movement * CameraSpeed;
            }
        }


        /// <summary>
        /// Draws the gameplay screen.
        /// </summary>
        public override void Draw(GameTime gameTime)
        {
			var graphics = ScreenManager.GraphicsDevice;
			var spriteBatch = ScreenManager.SpriteBatch;
			
			graphics.Clear(ClearOptions.Target, Color.CornflowerBlue, 0, 0);
			spriteBatch.Begin(SpriteSortMode.FrontToBack, BlendState.AlphaBlend);

			spriteBatch.Draw(_backgroundTexture, new Rectangle(0, 0, graphics.Viewport.Width, graphics.Viewport.Height), Color.White);

			// Draw terrain and bridges
			for (var y = 0; y < _session.Height; ++y)
				for (var x = 0; x < _session.Width; ++x)
				{
					var terrain = _session.Terrains[y, x];
					var tex = terrain.Type == "Mist" || terrain.Type == "BridgeSea"
						? _terrains[6].Texture
						: (terrain.Type == "BridgeRiver"
							? _terrains[9].Texture
							: (terrain.Type == "Road"
								? _terrains[0].Texture
								: terrain.Texture));
					var number = 0;
					if (terrain.Type == "Sea" || terrain.Type == "BridgeSea")
						number = (y > 0 && !_session.Terrains[y - 1, x].IsSea() ? 8 : 0)
								 + (x < _session.Width - 1 && !_session.Terrains[y, x + 1].IsSea() ? 4 : 0)
								 + (y < _session.Height - 1 && !_session.Terrains[y + 1, x].IsSea() ? 2 : 0)
								 + (x > 0 && !_session.Terrains[y, x - 1].IsSea() ? 1 : 0);
					else if (terrain.Type == "River" || terrain.Type == "BridgeRiver")
						number = (y > 0 && !_session.Terrains[y - 1, x].IsRiver() ? 8 : 0)
								 + (x < _session.Width - 1 && !_session.Terrains[y, x + 1].IsRiver() ? 4 : 0)
								 + (y < _session.Height - 1 && !_session.Terrains[y + 1, x].IsRiver() ? 2 : 0)
								 + (x > 0 && !_session.Terrains[y, x - 1].IsRiver() ? 1 : 0);
					tex.Draw(
						spriteBatch,
						y / 100f + 0.1f,
						new Vector2(
							_gridWidth * x - _camera.X,
							_gridHeight * y - _camera.Y + _gridHeight - _session.Terrains[y, x].Texture.Height),
						number);
					if ((terrain.Type == "Mist" || terrain.Type == "BridgeSea"
						|| terrain.Type == "BridgeRiver" || terrain.Type == "Road")
						&& _session.Buildings[y, x] == null)
						_session.Terrains[y, x].Texture.Draw(
							spriteBatch,
							y / 100f + 0.101f,
							new Vector2(
								_gridWidth * x - _camera.X,
								_gridHeight * y - _camera.Y + _gridHeight - _session.Terrains[y, x].Texture.Height),
							terrain.Type == "Road" || terrain.Type == "BridgeSea" || terrain.Type == "BridgeRiver"
								? (y > 0 && !_session.Terrains[y - 1, x].IsRoad() ? 8 : 0)
								  + (x < _session.Width - 1 && !_session.Terrains[y, x + 1].IsRoad() ? 4 : 0)
								  + (y < _session.Height - 1 && !_session.Terrains[y + 1, x].IsRoad() ? 2 : 0)
								  + (x > 0 && !_session.Terrains[y, x - 1].IsRoad() ? 1 : 0)
								: 0);
				}

	        // Draw available displacements
			if (_session.SelectedUnit != null && !_session.SelectedUnit.Moved)
				for (var y = 0; y < _session.Height; ++y)
					for (var x = 0; x < _session.Width; ++x)
						if (_session.AvailableMoves[y, x])
							_move.Draw(
								spriteBatch,
								0.80f,
								new Vector2(
									_gridWidth * x - _camera.X,
									_gridHeight * y - _camera.Y));

			// Draw available attacks
			for (var y = 0; y < _session.Height; ++y)
				for (var x = 0; x < _session.Width; ++x)
					if (_attacksShowing != null && _availableAttacksOther[y, x] != 0 && (_session.SelectedUnit != _attacksShowing || _session.SelectedUnit != null && _session.SelectedUnit.Moved || !_session.AvailableMoves[y, x])
						|| _session.SelectedUnit != null && _session.AvailableAttacks[y, x] == 2)
						_attack.Draw(
							spriteBatch,
							0.81f,
							new Vector2(
								_gridWidth * x - _camera.X,
								_gridHeight * y - _camera.Y));

			// Draw current moving path
			if (_session.MovePath != null && _session.SelectedUnit != null && (_session.MovePath.Any() && !_session.MovePath.Last().Occupied || _session.SelectedUnit.CanMoveAndAttack()))
				foreach (var n in _session.MovePath.Where(n => _session.AvailableMoves[n.Position.Y, n.Position.X] || _session.AvailableAttacks[n.Position.Y, n.Position.X] == 2))
				{
					spriteBatch.DrawString(_fontPopup, "" + n.DistanceTraveled,
						new Vector2(
							_gridWidth * n.Position.X - _camera.X,
							_gridHeight * n.Position.Y - _camera.Y),
							n.Friendly ? Color.Green : (n.Occupied ? Color.Black : Color.White),
							0f, Vector2.Zero, 1.0f, SpriteEffects.None, 1.0f);
					_attack.Draw(
						spriteBatch,
						0.82f,
						new Vector2(
							_gridWidth * n.Position.X - _camera.X,
							_gridHeight * n.Position.Y - _camera.Y));
				}

			// Draw buildings
			for (var y = 0; y < _session.Height; ++y)
				for (var x = 0; x < _session.Width; ++x)
					if (_session.Buildings[y, x] != null)
					{
						var texture = _texturesBuildings[_session.Buildings[y, x].Type];
						var pos = new Vector2(
							_gridWidth * x - _camera.X + (int)Math.Floor((double)(_gridWidth + texture.Width) / 2) - _gridWidth,
							_gridHeight * y - texture.Height + _gridHeight - _camera.Y);
						texture.Draw(
							spriteBatch,
							y / 100f + 0.103f,
							pos,
							_session.Buildings[y, x].Player == null ? 0 : _session.Buildings[y, x].Player.Version);
						if (_session.Buildings[y, x].CaptureStatus < 20)
							_capturing.Draw(spriteBatch, 0.91f, pos + new Vector2(0, texture.Height - 8));
					}

	        // Draw units
	        foreach (var u in _session.Units)
	        {
		        if (u == _session.SelectedUnit)
		        {
			        var texture = _texturesUnitsBig[u.Type];
					var pos = _gridWidth * u.Position - _camera - new Vector2(
						(int)Math.Floor((double)(_gridWidth + texture.Width) / 2) - _gridWidth,
						texture.Height - _gridHeight);
			        u.Draw(
						texture,
						spriteBatch,
						pos,
						u.Position.Y / 100f + 0.106f,
				        3 * (u.Player.Version - 1),
				        u.Moved && u.Player.Number == _session.CurrentPlayerNumber ? new Color(.6f, .6f, .6f) : Color.White,
				        u.Player.Number == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
		        }
		        else
			        _texturesUnitsPreview[u.Type].Draw(
				        spriteBatch,
				        u.Position.Y / 100f + 0.106f,
				        _gridWidth * u.Position - _camera,
						u.Player.Version - 1,
				        u.Moved && u.Player.Number == _session.CurrentPlayerNumber ? new Color(.6f, .6f, .6f) : Color.White,
				        u.Player.Number == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
				if (u.Life <= 90)
					_fontLife.Draw(
						spriteBatch,
						0.91f,
						_gridWidth * u.Position - _camera + new Vector2(_gridWidth - 8, _gridHeight - 8),
						(int)Math.Ceiling((double)u.Life / 10));
			}

			// Draw current case info
	        if (_cursorPos != _nullCursor)
	        {
		        var unitUnder = _session.UnitAt(_cursorPos);
		        var terrainUnder = _session.Terrains[(int)_cursorPos.Y, (int)_cursorPos.X];
				var buildingUnder = _session.Buildings[(int)_cursorPos.Y, (int)_cursorPos.X];
		        var topy = graphics.Viewport.Height - 58;
		        spriteBatch.Draw(
			        Color2Texture2D(Color.Black),
			        new Rectangle(0, topy, 140, 58),
			        new Rectangle(0, 0, 1, 1),
			        new Color(1, 1, 1, 0.4f),
					0f,
					Vector2.Zero,
					SpriteEffects.None,
					0.96f);

				// Unit info
		        if (unitUnder != null)
		        {
			        _texturesUnitsSmall[unitUnder.Type].Draw(
						spriteBatch,
						0.97f,
						new Vector2(2, topy - 8),
				        3*(unitUnder.Player.Version - 1),
						Color.White,
						SpriteEffects.FlipHorizontally);
					spriteBatch.DrawString(_fontPopup, DisplayNames.Unit(unitUnder.Type), new Vector2(34, topy + 2), Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.98f);
					spriteBatch.DrawString(_fontPopup, DisplayNames.Unit(unitUnder.Type), new Vector2(34, topy + 2), Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.99f);
		        }

				// Terrain info
				if (terrainUnder.Type == "Mist" || terrainUnder.Type == "BridgeSea")
					_terrains[6].Texture.Draw(spriteBatch, 0.97f, new Vector2(4, topy + 30));
				else if (terrainUnder.Type == "BridgeRiver")
					_terrains[9].Texture.Draw(spriteBatch, 0.97f, new Vector2(4, topy + 30));
				else if (terrainUnder.Type == "Road")
					_terrains[0].Texture.Draw(spriteBatch, 0.97f, new Vector2(4, topy + 30));
				terrainUnder.Texture.Draw(spriteBatch, 0.98f, new Vector2(4, topy + 30 + _gridHeight - terrainUnder.Texture.Height));

				// Building sprite
		        if (buildingUnder != null)
				{
					_texturesBuildings[buildingUnder.Type].Draw(spriteBatch, 0.99f, new Vector2(4, topy + 30 + +_gridHeight - _texturesBuildings[buildingUnder.Type].Height), buildingUnder.Player == null ? 0 : buildingUnder.Player.Version);
					for (var i = 0; i < 4; ++i)
						_star.Draw(spriteBatch, 0.99f, new Vector2(34 + 12 * i, topy + 44), 1);
					spriteBatch.DrawString(_fontPopup, DisplayNames.Building(buildingUnder.Type), new Vector2(34, topy + 30), Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.98f);
					spriteBatch.DrawString(_fontPopup, DisplayNames.Building(buildingUnder.Type), new Vector2(34, topy + 30), Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.99f);
		        }
		        else
				{
					for (var i = 0; i < 4; ++i)
						_star.Draw(spriteBatch, 0.99f, new Vector2(34 + 12 * i, topy + 44), i < terrainUnder.Defense ? 1 : 0);
					spriteBatch.DrawString(_fontPopup, DisplayNames.Terrain(terrainUnder.Type), new Vector2(34, topy + 30), Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.98f);
					spriteBatch.DrawString(_fontPopup, DisplayNames.Terrain(terrainUnder.Type), new Vector2(34, topy + 30), Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.99f);
		        }
	        }

	        // User Interface (15px per number)
			var day = string.Format(Strings.Hud_Day, _session.Turn);
			spriteBatch.DrawString(_font, day, new Vector2(13, 9), Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.90f);
			spriteBatch.DrawString(_font, day, new Vector2(12, 8), Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.91f);
			for (var i = 0; i < _session.Players.Length; ++i)
			{
				var money = string.Format(Strings.Hud_PlayerMoney, _session.Players[i].Number, _session.Players[i].Money) + " €";
				spriteBatch.DrawString(_font, money, new Vector2(graphics.Viewport.Width - 220, 9 + 30 * i), Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.90f);
				spriteBatch.DrawString(_font, money, new Vector2(graphics.Viewport.Width - 221, 8 + 30 * i), Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.91f);
			}
			
			// Context menu (popup)
	        if (_showContextMenu)
			{
				for (var i = 0; i < _contextMenus.Length; ++i)
				{
					var on = new Rectangle(_contextMenuPos.X + 2 - (int)_camera.X, _contextMenuPos.Y + 2 + 16 * i - (int)_camera.Y, _contextMaxWidth + 2 + _popupLeft.Width + _popupRight.Width, 16).Contains(Souris.Get().Position);
					var dec = on ? 0.001f : 0;
					(on ? _popupLeftOn : _popupLeft).Draw(spriteBatch, 0.94f + dec, new Vector2(_contextMenuPos.X, _contextMenuPos.Y + 16 * i) - _camera);
					for (var j = 0; j < _contextMaxWidth + 2; ++j)
						(on ? _popupMidOn : _popupMid).Draw(spriteBatch, 0.94f + dec, new Vector2(_contextMenuPos.X + j + _popupLeft.Width, _contextMenuPos.Y + 16 * i) - _camera);
					(on ? _popupRightOn : _popupRight).Draw(spriteBatch, 0.94f + dec, new Vector2(_contextMenuPos.X + _contextMaxWidth + 2 + _popupLeft.Width, _contextMenuPos.Y + 16 * i) - _camera);
					spriteBatch.DrawString(_fontPopup, _contextMenuLabels[i], new Vector2(_contextMenuPos.X + 9, _contextMenuPos.Y + 16 * i + 3) - _camera, Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.95f);
					spriteBatch.DrawString(_fontPopup, _contextMenuLabels[i], new Vector2(_contextMenuPos.X + 8, _contextMenuPos.Y + 16 * i + 2) - _camera, Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.96f);
				}
	        }

			// Frame rate (under the day) and debug information (bottom centre), when enabled
			_overlay.FrameDrawn();
			if (_overlay.ShowFps)
				DrawOverlayText(spriteBatch, _overlay.FpsText, new Vector2(12, 40));
			if (_overlay.ShowDebugInfo)
			{
				var pathLength = _session.MovePath != null && _session.MovePath.Any() ? _session.MovePath.Last().DistanceTraveled : -1;
				var info = DebugOverlay.DebugInfoText(GC.GetTotalMemory(false), _camera, pathLength);
				DrawOverlayText(spriteBatch, info, new Vector2(graphics.Viewport.Width / 2f, graphics.Viewport.Height - 28));
			}

			// Cursor
			if (_cursorPos != _nullCursor)
				_cursor.Draw(spriteBatch, 0.899f, _cursorPos * _gridWidth - _camera);

			spriteBatch.End();

            // If the game is transitioning on or off, fade it out to black.
            if (TransitionPosition > 0 || _pauseAlpha > 0)
				ScreenManager.FadeBackBufferToBlack(MathHelper.Lerp(1f - TransitionAlpha, 1f, _pauseAlpha / 2));
        }

		private void DrawOverlayText(SpriteBatch spriteBatch, string text, Vector2 position)
		{
			spriteBatch.DrawString(_fontDebug, text, position + Vector2.One, Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.999f);
			spriteBatch.DrawString(_fontDebug, text, position, Color.Orange, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 1.0f);
		}

		private Texture2D Color2Texture2D(Color color)
		{
			if (!_colors.ContainsKey(color))
				_colors.Add(color, CreateRectangle(1, 1, color));
			return _colors[color];
		}
		private Texture2D CreateRectangle(int width, int height, Color col, Color border, int size = 1)
		{
			var rectangleTexture = new Texture2D(ScreenManager.GraphicsDevice, width, height, false, SurfaceFormat.Color);
			var color = new Color[width * height];
			for (var i = 0; i < color.Length; i++)
				color[i] = (i < width * size || i >= color.Length - width * size || i % width < size || i % width >= width - size ? border : col);
			rectangleTexture.SetData(color);
			return rectangleTexture;
		}
	    private Texture2D CreateRectangle(int width, int height, Color col)
	    {
		    return CreateRectangle(width, height, col, col);
	    }

		/*private Rectangle ContextMenuRect(int dec = 0, Vector2? camera = null)
	    {
			return new Rectangle(
				_contextMenuPos.X + dec - (camera.HasValue ? (int)camera.Value.X : 0),
				_contextMenuPos.Y + dec - (camera.HasValue ? (int)camera.Value.Y : 0),
				20 + _contextMaxWidth - dec * 2,
				10 + 30 * _contextMenus.Length - dec * 2);
	    }*/

		/// <summary>
		/// Opens a context menu at the mouse position.
		/// </summary>
		private void ShowContextMenu(ContextMenuRequest menu)
		{
			_contextMenuContext = menu.Context;
			_contextMenus = menu.Actions.ToArray();
			_contextMenuLabels = menu.Prices != null
				// Build menu: localized unit name and price
				? menu.Actions.Select(a => a == GameSession.ActionCancel
					? Strings.Action_Cancel
					: DisplayNames.Unit(a) + " - " + menu.Prices[a] + " €").ToArray()
				: menu.Actions.Select(ActionLabel).ToArray();
			_showContextMenu = true;
			_contextMenuPos = new Point(Souris.Get().X + (int)_camera.X, Souris.Get().Y + (int)_camera.Y);

			_contextMaxWidth = 0;
			foreach (var m in _contextMenuLabels)
			{
				var len = (int)_fontPopup.MeasureString(m).X;
				if (len > _contextMaxWidth)
					_contextMaxWidth = len;
			}
		}

		private static string ActionLabel(string action)
		{
			switch (action)
			{
				case GameSession.ActionMove: return Strings.Action_Move;
				case GameSession.ActionAttack: return Strings.Action_Attack;
				case GameSession.ActionCapture: return Strings.Action_Capture;
				case GameSession.ActionWait: return Strings.Action_Wait;
				case GameSession.ActionMerge: return Strings.Action_Merge;
				case GameSession.ActionCancel: return Strings.Action_Cancel;
				case GameSession.ActionEndTurn: return Strings.Action_EndTurn;
				default: return action;
			}
		}
    }
}
