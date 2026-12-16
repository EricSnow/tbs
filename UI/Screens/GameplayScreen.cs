using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Settings;
using TBS.Core.Units;
using TBS.UI.Input;
using TBS.UI.Layout;
using TBS.UI.Rendering;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
    /// <summary>
    /// This screen implements the actual game logic. It is just a
    /// placeholder to get the idea across: you'll probably want to
    /// put some more interesting gameplay in here!
    /// </summary>
    internal class GameplayScreen : GameScreen
    {
        ContentManager _content;
		float _pauseAlpha;

		private const int CameraSpeed = 5;
		private readonly Vector2 _nullCursor;
	    private bool _isAnimating;

	    private Sprite _cursor, _move, _attack;
	    private int _gridWidth, _gridHeight;
		private readonly Terrain[] _terrains;
		private TerrainSprites _terrainSprites;
		private readonly UnitAnimations _animations = new UnitAnimations();
		private readonly Dictionary<string, Sprite> _texturesBuildings = new Dictionary<string, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsSmall = new Dictionary<string, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsPreview = new Dictionary<string, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsBig = new Dictionary<string, Sprite>();
		private Texture2D _backgroundTexture;
		private SpriteFont _font, _fontDebug, _fontPopup;
	    private Sprite _fontLife, _capturing, _star, _shield, _flag;
		private Vector2 _cursorPos;
		private readonly GameSession _session;
		private bool _gameOverShown;
		private readonly UnitDetailsCache _unitDetails = new UnitDetailsCache();

		private Sprite _popupLeft, _popupMid, _popupRight, _popupLeftOn, _popupMidOn, _popupRightOn;

	    private BoardView _view;
	    private BoardRenderer _renderer;
		private UnitSheets _unitSheets;
		private int[,] _availableAttacksOther;
	    private Unit _attacksShowing;
		private readonly HoverRanges _hover;

		private bool _showContextMenu;
	    private string _contextMenuContext;
	    private string[] _contextMenus;      // entry IDs (GameSession.Action* constants or unit types)
	    private string[] _contextMenuLabels; // localized text shown for each entry
		private Vector2 _contextMenuAnchor;  // world position the context menu was opened at
	    private int _contextMaxWidth;

		private readonly DebugOverlay _overlay;
		private readonly SettingsManager _settingsManager;
		private readonly AITurnPlayback _aiTurn;
		private string _aiSettingsProblems;
		private readonly Dictionary<Color, Texture2D> _colors = new Dictionary<Color, Texture2D>();

	    public GameplayScreen(ILoggerFactory logging, string mapName)
        {
		    TransitionOnTime = TimeSpan.FromSeconds(1.5);
			TransitionOffTime = TimeSpan.FromSeconds(0.5);

			_nullCursor = new Vector2(-1, -1);
			_terrains = GameData.CreateTerrains();

			// The AI's settings files (#31); a bad file falls back to the built-in
			// settings, and the player is told when the screen appears. The decisions
			// log what they decide at Debug level (#88).
			var decisions = AIRulesFiles.Load(logging);
			var log = logging.CreateLogger<GameplayScreen>();
			foreach (var problem in decisions.Problems)
				log.LogWarning("The AI's settings file couldn't be used: {Problem}", problem);
			_aiSettingsProblems = AIRulesFiles.ProblemsMessage(decisions);

			// Load the map. Player 1 is human, the others are AI.
			var map = new MapStore(logging.CreateLogger<MapStore>()).Load(mapName, _terrains, UnitCatalog.Load(), (index, version) => index == 0
				? new Player(index + 1, version)
				: new PlayerAI(index + 1, version, 0, decisions));
			_session = new GameSession(map);
			_availableAttacksOther = new int[_session.Height, _session.Width];
			_hover = new HoverRanges(_session);
			_settingsManager = new SettingsManager(logging.CreateLogger<SettingsManager>());
			var settings = _settingsManager.Load<GeneralSettings>();
			_overlay = DebugOverlay.FromSettings(settings);
			_aiTurn = new AITurnPlayback(_session, settings.AISpeed, SlideAIUnit);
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

			_terrainSprites = TerrainSprites.Load(_content);
			_gridWidth = _terrainSprites.TileSize.X;
			_gridHeight = _terrainSprites.TileSize.Y;

			_texturesBuildings.Add("Headquarter", new Sprite(_content.Load<Texture2D>("Buildings/Headquarter"), 6, 4));
			_texturesBuildings.Add("City", new Sprite(_content.Load<Texture2D>("Buildings/City"), 6, 4));
			_texturesBuildings.Add("Factory", new Sprite(_content.Load<Texture2D>("Buildings/Factory"), 6, 4));
			_texturesBuildings.Add("Port", new Sprite(_content.Load<Texture2D>("Buildings/Port"), 6, 4));
			_texturesBuildings.Add("Airport", new Sprite(_content.Load<Texture2D>("Buildings/Airport"), 6, 4));

			_unitSheets = new UnitSheets(ScreenManager.GraphicsDevice);
			foreach (var u in UnitSpriteFiles.Names)
			{
				_texturesUnitsSmall.Add(u.Key, new Sprite(_unitSheets.WithAllColours(_content.Load<Texture2D>("Units/Small/" + u.Value), 3), 3 * UnitColours.Count, 3, 200));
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
			_star = new Sprite(_content.Load<Texture2D>("Star"), 2);
			_shield = new Sprite(_content.Load<Texture2D>("Shield"));
			_flag = new Sprite(_content.Load<Texture2D>("Flag"));

			// The map fills the space between the HUD bars (see FitView).
			_renderer = new BoardRenderer(ScreenManager.GraphicsDevice);
			_view = new BoardView(BoardRenderer.WorldFor(_session.Width, _session.Height, new Point(_gridWidth, _gridHeight),
				_terrainSprites.All
					.Concat(_texturesBuildings.Values)
					.Concat(_texturesUnitsBig.Values)
					.Concat(_texturesUnitsPreview.Values)));
			FitView();

			if (_aiSettingsProblems != null)
			{
				ScreenManager.AddScreen(new MessageBoxScreen(_aiSettingsProblems, false), ControllingPlayer);
				_aiSettingsProblems = null;
			}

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

			// The window may have been resized, or the HUD grown (more digits of money).
			FitView();

		    // Frame rate counter
		    _overlay.Update(gameTime.ElapsedGameTime);

			// Update textures for animations
			_terrainSprites.Update(gameTime);
			foreach (var sprite in _texturesBuildings.Values
				.Concat(_texturesUnitsBig.Values)
				.Concat(_texturesUnitsPreview.Values)
				.Concat(_texturesUnitsSmall.Values))
				sprite.Update(gameTime);
			_cursor.Update(gameTime);

			// The AI plays its turn one unit at a time (#22); Enter or a click skips the rest.
			if (_aiTurn.IsPlaying)
			{
				_animations.Update(gameTime.ElapsedGameTime);
				if (KeyboardTracker.Get().NewPress(Keys.Enter) || MouseTracker.Get().Clicked(MouseButton.Left))
					_aiTurn.Skip();
				else
					_aiTurn.Update(gameTime.ElapsedGameTime);
				UpdateCursor();
				return;
			}

			// Update moving animations
			if (_animations.Update(gameTime.ElapsedGameTime))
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
		    if (_showContextMenu && MouseTracker.Get().Clicked(MouseButton.Left))
		    {
				var rect = ContextMenuHitBox();
			    if (rect.Contains(MouseTracker.Get().Position))
			    {
				    var index = (int)Math.Floor((double)(MouseTracker.Get().Y - rect.Y) / 16f);
					var selected = _contextMenus[index];
					if ((selected == GameSession.ActionMove || selected == GameSession.ActionMoveDefend || selected == GameSession.ActionDrop) && _contextMenuContext != GameSession.ContextBuild)
					{
						// Slide the unit from where it is now to the new tile. It is no
						// longer selected once it has moved, so it slides on the map.
						var unit = _session.SelectedUnit;
						_animations.Start(unit, _gridWidth * unit.Position, 1000);
						_isAnimating = true;
					}
					var message = _session.Execute(_contextMenuContext, selected, _cursorPos);
					if (message != null)
						ScreenManager.AddScreen(new MessageBoxScreen(message, false), ControllingPlayer);
			    }
				_showContextMenu = false;
			    noSelect = true;
		    }

			// Update cursor position
	        if (!_showContextMenu)
				UpdateCursor();

			// Right click: show a unit's attack range while held, or deselect
		    if (_attacksShowing != null && !MouseTracker.Get().Pressed(MouseButton.Right))
			{
				_availableAttacksOther = new int[_session.Height, _session.Width];
				_attacksShowing = null;
		    }
		    else if (MouseTracker.Get().Clicked(MouseButton.Right))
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
			if (MouseTracker.Get().Clicked(MouseButton.Left) && _cursorPos != _nullCursor && !noSelect)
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

			// Move and attack ranges of the unit under the cursor (#94)
			_hover.Update(_cursorPos, !_showContextMenu && !_isAnimating && _attacksShowing == null);
        }


		/// <summary>The tile under the mouse, or none.</summary>
		private void UpdateCursor()
		{
			var tile = _view.TileAt(MouseTracker.Get().Position, new Point(_gridWidth, _gridHeight), new Point(_session.Width, _session.Height));
			_cursorPos = tile.HasValue ? tile.Value.ToVector2() : _nullCursor;
		}

		/// <summary>Slides an AI unit from the tile it started on to where it is now (#22).</summary>
		private void SlideAIUnit(AIStep step, int milliseconds)
		{
			_animations.Start(step.Unit, _gridWidth * step.From, milliseconds);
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
				if (_overlay.HandleInput(KeyboardTracker.Get(), _settingsManager) && _overlay.LastSaveError != null)
					ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Settings_SaveFailed, _overlay.LastSaveError), false), ControllingPlayer);

				// Camera movement
				var movement = Vector2.Zero;
				movement.X += gamePadState.ThumbSticks.Left.X;
				movement.Y += gamePadState.ThumbSticks.Left.Y;
				if (KeyboardTracker.Get().Pressed(Keys.Left))
					movement.X--;
				if (KeyboardTracker.Get().Pressed(Keys.Right))
					movement.X++;
				if (KeyboardTracker.Get().Pressed(Keys.Up))
					movement.Y--;
				if (KeyboardTracker.Get().Pressed(Keys.Down))
					movement.Y++;
				// Only scrolls when the map is too big to show whole.
				_view.Scroll(movement * CameraSpeed);
            }
        }


        /// <summary>
        /// Draws the gameplay screen: the map, scaled to fill the space between
        /// the HUD bars, then the HUD at screen size on top.
        /// </summary>
        public override void Draw(GameTime gameTime)
        {
			var graphics = ScreenManager.GraphicsDevice;
			var spriteBatch = ScreenManager.SpriteBatch;
			var topBar = FitView();

			// The map, in world pixels
			_renderer.Begin(spriteBatch, _view);

			BoardRenderer.DrawTerrain(spriteBatch, _terrainSprites, _session.Terrains, _session.Buildings, _gridWidth, _gridHeight);

	        // Draw available displacements
			if (_session.SelectedUnit != null && !_session.SelectedUnit.Moved)
				for (var y = 0; y < _session.Height; ++y)
					for (var x = 0; x < _session.Width; ++x)
						if (_session.AvailableMoves[y, x])
							_move.Draw(
								spriteBatch,
								0.80f,
								new Vector2(
									_gridWidth * x,
									_gridHeight * y));

			// Draw the ranges of the unit under the cursor (#94)
			for (var y = 0; y < _session.Height; ++y)
				for (var x = 0; x < _session.Width; ++x)
				{
					var at = new Vector2(_gridWidth * x, _gridHeight * y);
					if (_hover.ShowsMove(x, y))
						_move.Draw(spriteBatch, 0.80f, at);
					if (_hover.ShowsAttack(x, y))
						_attack.Draw(spriteBatch, 0.81f, at);
				}

			// Draw available attacks
			for (var y = 0; y < _session.Height; ++y)
				for (var x = 0; x < _session.Width; ++x)
					if (_attacksShowing != null && _availableAttacksOther[y, x] != 0 && (_session.SelectedUnit != _attacksShowing || _session.SelectedUnit != null && _session.SelectedUnit.Moved || !_session.AvailableMoves[y, x])
						|| _session.SelectedUnit != null && _session.AvailableAttacks[y, x] == 2)
						_attack.Draw(
							spriteBatch,
							0.81f,
							new Vector2(
								_gridWidth * x,
								_gridHeight * y));

			// Draw current moving path
			if (_session.MovePath != null && _session.SelectedUnit != null && (_session.MovePath.Any() && !_session.MovePath.Last().Occupied || _session.SelectedUnit.CanMoveAndAttack()))
				foreach (var n in _session.MovePath.Where(n => _session.AvailableMoves[n.Position.Y, n.Position.X] || _session.AvailableAttacks[n.Position.Y, n.Position.X] == 2))
				{
					spriteBatch.DrawString(_fontPopup, "" + n.DistanceTraveled,
						new Vector2(
							_gridWidth * n.Position.X,
							_gridHeight * n.Position.Y),
							n.Friendly ? Color.Green : (n.Occupied ? Color.Black : Color.White),
							0f, Vector2.Zero, 1.0f, SpriteEffects.None, 1.0f);
					_attack.Draw(
						spriteBatch,
						0.82f,
						new Vector2(
							_gridWidth * n.Position.X,
							_gridHeight * n.Position.Y));
				}

			BoardRenderer.DrawBuildings(spriteBatch, _session.Buildings, _texturesBuildings, _capturing, _gridWidth, _gridHeight);

	        // Draw units
	        foreach (var u in _session.Units)
	        {
				// Where the unit is drawn: part way to its tile while it slides there.
				var at = _animations.DrawPosition(u, _gridWidth * u.Position);
		        if (u == _session.SelectedUnit)
		        {
			        var texture = _texturesUnitsBig[u.Type];
					var pos = _gridWidth * u.Position - new Vector2(
						(int)Math.Floor((double)(_gridWidth + texture.Width) / 2) - _gridWidth,
						texture.Height - _gridHeight);
			        texture.Draw(
						spriteBatch,
						u.Position.Y / 100f + 0.106f,
						pos,
				        3 * (u.Player.Version - 1),
				        u.Moved && u.Player.Number == _session.CurrentPlayerNumber ? new Color(.6f, .6f, .6f) : Color.White,
				        u.Player.Number == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
		        }
		        else
			        _texturesUnitsPreview[u.Type].Draw(
				        spriteBatch,
				        u.Position.Y / 100f + 0.106f,
				        at,
						u.Player.Version - 1,
				        u.Moved && u.Player.Number == _session.CurrentPlayerNumber ? new Color(.6f, .6f, .6f) : Color.White,
				        u.Player.Number == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
				// Always shown, 10 for a new unit (#33).
				var digits = LifeLabel.Digits(u.ShownLife);
				for (var d = 0; d < digits.Count; ++d)
					_fontLife.Draw(
						spriteBatch,
						0.91f,
						at + new Vector2(_gridWidth + LifeLabel.Offset(d, digits.Count), _gridHeight - 8),
						digits[d]);

				// How many units are aboard (at most a few), opposite the life.
				if (u.Cargo.Count > 0)
					_fontLife.Draw(
						spriteBatch,
						0.91f,
						at + new Vector2(0, _gridHeight - 8),
						Math.Min(u.Cargo.Count, 9),
						Color.Gold);

				// A gold shield in the top left while the unit defends (#51).
				if (u.Defending)
					_shield.Draw(spriteBatch, 0.91f, at);
			}

			// Cursor
			if (_cursorPos != _nullCursor)
				_cursor.Draw(spriteBatch, 0.899f, _cursorPos * _gridWidth);

			_renderer.End(spriteBatch);

			// The window: background, the map, and the HUD at screen size
			graphics.Clear(ClearOptions.Target, Color.CornflowerBlue, 0, 0);
			spriteBatch.Begin(SpriteSortMode.FrontToBack, BlendState.AlphaBlend, SamplerState.LinearClamp);

			spriteBatch.Draw(_backgroundTexture, new Rectangle(0, 0, graphics.Viewport.Width, graphics.Viewport.Height), Color.White);
			_renderer.Present(spriteBatch, _view, 0.05f);

			// HUD bars
			var barColor = new Color(0, 0, 0, 0.35f);
			spriteBatch.Draw(Color2Texture2D(Color.White), new Rectangle(0, 0, graphics.Viewport.Width, topBar.Height), null, barColor, 0f, Vector2.Zero, SpriteEffects.None, 0.85f);
			spriteBatch.Draw(Color2Texture2D(Color.White), new Rectangle(0, graphics.Viewport.Height - HudLayout.BottomBarHeight, graphics.Viewport.Width, HudLayout.BottomBarHeight), null, barColor, 0f, Vector2.Zero, SpriteEffects.None, 0.85f);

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

					// A flag after the name for units that can capture buildings (#45).
					if (unitUnder.CanCapture)
					{
						var nameWidth = _fontPopup.MeasureString(DisplayNames.Unit(unitUnder.Type)).X;
						_flag.Draw(spriteBatch, 0.99f, new Vector2(34 + nameWidth + 4, topy + 4));
					}

					// Life, movement, weapons and range, to the right of the box (#33).
					var lines = _unitDetails.Lines(unitUnder);
					var lineHeight = HudLayout.BottomBarHeight / 4;
					for (var i = 0; i < lines.Count; ++i)
					{
						var at = new Vector2(148, topy + 2 + i * lineHeight);
						spriteBatch.DrawString(_fontPopup, lines[i], at + Vector2.One, Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.98f);
						spriteBatch.DrawString(_fontPopup, lines[i], at, Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.99f);
					}
		        }

				// Terrain info
				var underlay = TerrainSprites.UnderlayFor(terrainUnder.Type);
				if (underlay != null)
					_terrainSprites.For(underlay).Draw(spriteBatch, 0.97f, new Vector2(4, topy + 30));
				var terrainSprite = _terrainSprites.For(terrainUnder);
				terrainSprite.Draw(spriteBatch, 0.98f, new Vector2(4, topy + 30 + _gridHeight - terrainSprite.Height));

				// Building sprite
		        if (buildingUnder != null)
				{
					_texturesBuildings[buildingUnder.Type].Draw(spriteBatch, 0.99f, new Vector2(4, topy + 30 + +_gridHeight - _texturesBuildings[buildingUnder.Type].Height), buildingUnder.Player == null ? 0 : buildingUnder.Player.Version);
					for (var i = 0; i < 4; ++i)
						_star.Draw(spriteBatch, 0.99f, new Vector2(34 + 12 * i, topy + 44), i < buildingUnder.Defense ? 1 : 0);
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

	        // Day and money (top bar)
			var day = string.Format(Strings.Hud_Day, _session.Turn);
			spriteBatch.DrawString(_font, day, topBar.Day + Vector2.One, Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.90f);
			spriteBatch.DrawString(_font, day, topBar.Day, Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.91f);
			for (var i = 0; i < _session.Players.Length; ++i)
			{
				var money = MoneyText(_session.Players[i]);
				spriteBatch.DrawString(_font, money, topBar.Money[i] + Vector2.One, Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.90f);
				spriteBatch.DrawString(_font, money, topBar.Money[i], Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.91f);
			}

			// What attacking the enemy under the cursor would do (#94)
			if (_session.ForecastAt(_cursorPos) is AttackForecast forecast)
			{
				var text = string.Format(Strings.Forecast_Attack, forecast.Dealt, forecast.Taken);
				var padding = new Point(4, 2);
				var size = _fontPopup.MeasureString(text).ToPoint() + padding + padding;
				var pos = _view.LabelAbove(_cursorPos.ToPoint(), new Point(_gridWidth, _gridHeight), size, graphics.Viewport.Bounds);
				spriteBatch.Draw(Color2Texture2D(Color.Black), new Rectangle(pos, size), null, new Color(1, 1, 1, 0.8f), 0f, Vector2.Zero, SpriteEffects.None, 0.93f);
				spriteBatch.DrawString(_fontPopup, text, (pos + padding).ToVector2(), Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.935f);
			}

			// Context menu (popup), at screen size next to where it was opened
	        if (_showContextMenu)
			{
				var pos = ContextMenuPosition();
				for (var i = 0; i < _contextMenus.Length; ++i)
				{
					var on = new Rectangle(pos.X + 2, pos.Y + 2 + 16 * i, _contextMaxWidth + 2 + _popupLeft.Width + _popupRight.Width, 16).Contains(MouseTracker.Get().Position);
					var dec = on ? 0.001f : 0;
					(on ? _popupLeftOn : _popupLeft).Draw(spriteBatch, 0.94f + dec, new Vector2(pos.X, pos.Y + 16 * i));
					for (var j = 0; j < _contextMaxWidth + 2; ++j)
						(on ? _popupMidOn : _popupMid).Draw(spriteBatch, 0.94f + dec, new Vector2(pos.X + j + _popupLeft.Width, pos.Y + 16 * i));
					(on ? _popupRightOn : _popupRight).Draw(spriteBatch, 0.94f + dec, new Vector2(pos.X + _contextMaxWidth + 2 + _popupLeft.Width, pos.Y + 16 * i));
					spriteBatch.DrawString(_fontPopup, _contextMenuLabels[i], new Vector2(pos.X + 9, pos.Y + 16 * i + 3), Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.95f);
					spriteBatch.DrawString(_fontPopup, _contextMenuLabels[i], new Vector2(pos.X + 8, pos.Y + 16 * i + 2), Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.96f);
				}
	        }

			// Frame rate (bottom right) and debug information (bottom centre), when enabled
			_overlay.FrameDrawn();
			var overlayY = graphics.Viewport.Height - 28;
			if (_overlay.ShowFps)
			{
				var fps = _overlay.FpsText;
				DrawOverlayText(spriteBatch, fps, new Vector2(graphics.Viewport.Width - HudLayout.Margin - _fontDebug.MeasureString(fps).X, overlayY));
			}
			if (_overlay.ShowDebugInfo)
			{
				var pathLength = _session.MovePath != null && _session.MovePath.Any() ? _session.MovePath.Last().DistanceTraveled : -1;
				var debugInfo = DebugOverlay.DebugInfoText(GC.GetTotalMemory(false), _view.Camera.ToVector2(), pathLength);
				DrawOverlayText(spriteBatch, debugInfo, new Vector2((float)Math.Floor((graphics.Viewport.Width - _fontDebug.MeasureString(debugInfo).X) / 2), overlayY));
			}

			spriteBatch.End();

            // If the game is transitioning on or off, fade it out to black.
            if (TransitionPosition > 0 || _pauseAlpha > 0)
				ScreenManager.FadeBackBufferToBlack(MathHelper.Lerp(1f - TransitionAlpha, 1f, _pauseAlpha / 2));
        }

		private static string MoneyText(Player player) =>
			string.Format(Strings.Hud_PlayerMoney, player.Number, player.Money) + " €";

		/// <summary>
		/// Lays out the HUD for the current window and fits the map into the space
		/// left between the bars.
		/// </summary>
		private HudTopBar FitView()
		{
			var viewport = ScreenManager.GraphicsDevice.Viewport;
			var topBar = HudLayout.LayoutTopBar(
				viewport.Width,
				_font.MeasureString(string.Format(Strings.Hud_Day, _session.Turn)).X,
				_session.Players.Select(p => _font.MeasureString(MoneyText(p)).X).ToArray(),
				_font.LineSpacing);
			_view.Fit(HudLayout.MapArea(viewport.Bounds, topBar.Height, HudLayout.BottomBarHeight));
			return topBar;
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
			_contextMenuAnchor = _view.ScreenToWorld(MouseTracker.Get().Position);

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
				case GameSession.ActionDefend: return Strings.Action_Defend;
				case GameSession.ActionMoveDefend: return Strings.Action_MoveDefend;
				case GameSession.ActionMerge: return Strings.Action_Merge;
				case GameSession.ActionBoard: return Strings.Action_Board;
				case GameSession.ActionDrop: return Strings.Action_Drop;
				case GameSession.ActionCancel: return Strings.Action_Cancel;
				case GameSession.ActionEndTurn: return Strings.Action_EndTurn;
				default: return action;
			}
		}
    }
}
