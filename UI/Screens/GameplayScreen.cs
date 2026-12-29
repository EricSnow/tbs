using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TBS.AI;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Saves;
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
		private readonly Point _nullCursor;
		private bool _isAnimating;

		private Sprite _cursor, _move, _attack;
		private int _gridWidth, _gridHeight;
		private readonly Terrain[] _terrains;
		private TerrainSprites _terrainSprites;
		private readonly UnitAnimations _animations = new UnitAnimations();
		private readonly Dictionary<BuildingType, Sprite> _texturesBuildings = new Dictionary<BuildingType, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsSmall = new Dictionary<string, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsPreview = new Dictionary<string, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsBig = new Dictionary<string, Sprite>();
		private Texture2D _backgroundTexture;
		private SpriteFont _font, _fontDebug, _fontPopup;
		private Sprite _fontLife, _capturing, _star, _shield, _flag;
		private Point _cursorPos;
		private readonly GameSession _session;
		private bool _gameOverShown;
		private readonly UnitDetailsCache _unitDetails = new UnitDetailsCache();

		private Sprite _popupLeft, _popupMid, _popupRight, _popupLeftOn, _popupMidOn, _popupRightOn;

		private BoardView _view;
		private BoardRenderer _renderer;
		private ArtLibrary _art;
		private readonly HoverRanges _hover;
		private readonly BoardInteraction _board;
		private readonly TurnHandover _handover;

		private IReadOnlyList<string> _contextMenuLabels; // localized text shown for each entry
		private int[] _contextMenuLabelWidths;
		private Vector2 _contextMenuAnchor;  // world position the context menu was opened at

		private readonly DebugOverlay _overlay;
		private readonly SettingsManager _settingsManager;
		private readonly AITurnPlayback _aiTurn;
		private readonly Autosave _autosave;
		private string _aiSettingsProblems;
		private readonly Dictionary<Color, Texture2D> _colors = new Dictionary<Color, Texture2D>();

		/// <summary>Starts a new game on a map. Player 1 is human, the others are AI.</summary>
		/// <param name="logging">Where to get loggers.</param>
		/// <param name="mapName">The map to play on.</param>
		/// <param name="teams">Each player's team (#127), in turn order.</param>
		/// <param name="fog">Whether to play with fog of war (#186).</param>
		public static GameplayScreen ForMap(ILoggerFactory logging, string mapName, IReadOnlyList<Team> teams, FogOption fog) =>
			new GameplayScreen(logging, new SaveStore(logging.CreateLogger<SaveStore>()), false, (terrains, catalog, decisions) => fog.StartOn(
				new MapStore(logging.CreateLogger<MapStore>()).Load(mapName, terrains, catalog, (index, version) => index == 0
					? new Player(index + 1, version) { Team = teams[index] }
					: new PlayerAI(index + 1, version, 0, decisions) { Team = teams[index] })));

		/// <summary>Goes on with a saved game (#95).</summary>
		public static GameplayScreen ForSavedGame(ILoggerFactory logging, SaveStore store, string name) =>
			new GameplayScreen(logging, store, Autosave.IsReservedName(name), (terrains, catalog, decisions) => store.Load(name, terrains, catalog, decisions));

		/// <param name="logging">Where to get loggers.</param>
		/// <param name="saves">Where the game saves itself at the start of each person's turn (#179).</param>
		/// <param name="loadedFromAutosave">Whether the game was loaded from that automatic save.</param>
		/// <param name="createSession">Creates the game to play, from the terrain table, the unit types and the AI's decisions.</param>
		private GameplayScreen(ILoggerFactory logging, SaveStore saves, bool loadedFromAutosave, Func<Terrain[], UnitCatalog, DecisionFactory, GameSession> createSession)
		{
			TransitionOnTime = TimeSpan.FromSeconds(1.5);
			TransitionOffTime = TimeSpan.FromSeconds(0.5);

			_nullCursor = new Point(-1, -1);
			_terrains = GameData.CreateTerrains();

			// The AI's settings files (#31); a bad file falls back to the built-in
			// settings, and the player is told when the screen appears. The decisions
			// log what they decide at Debug level (#88).
			var decisions = AIRulesFiles.Load(logging);
			var log = logging.CreateLogger<GameplayScreen>();
			foreach (var problem in decisions.Problems)
				log.LogWarning("The AI's settings file couldn't be used: {Problem}", problem);
			_aiSettingsProblems = AIRulesFiles.ProblemsMessage(decisions);

			_session = createSession(_terrains, UnitCatalog.Load(), decisions);
			_hover = new HoverRanges(_session);
			_board = new BoardInteraction(_session);
			_handover = new TurnHandover(_session);
			_settingsManager = new SettingsManager(logging.CreateLogger<SettingsManager>());
			var settings = _settingsManager.Load<GeneralSettings>();
			_overlay = DebugOverlay.FromSettings(settings);
			_aiTurn = new AITurnPlayback(_session, settings.AISpeed, StartSlide);
			_autosave = new Autosave(saves, _session, _terrains, loadedFromAutosave, logging.CreateLogger<Autosave>());
		}

        /// <summary>
        /// Load graphics content for the game.
        /// </summary>
		public override void LoadContent()
		{
			if (_content == null)
				_content = new ContentManager(ScreenManager.Game.Services, "Content");

			_art ??= ((TbsGame)ScreenManager.Game).CreateArtLibrary();
			_backgroundTexture = _art.Texture("Menu/Background");
			_cursor = _art.Sprite("Terrains/Medium/Cursor");
			_move = _art.Sprite("Terrains/Medium/Move");
			_attack = _art.Sprite("Terrains/Medium/Attack");
			_capturing = _art.Sprite("Capturing");

			_terrainSprites = TerrainSprites.Load(_art);
			_gridWidth = _terrainSprites.TileSize.X;
			_gridHeight = _terrainSprites.TileSize.Y;

			foreach (var type in GameData.BuildingTypes)
				_texturesBuildings.Add(type, _art.Sprite("Buildings/" + type));

			foreach (var u in UnitSpriteFiles.Names)
			{
				_texturesUnitsSmall.Add(u.Key, _art.Sprite("Units/Small/" + u.Value, 200));
				_texturesUnitsPreview.Add(u.Key, _art.Sprite("Units/Preview/" + u.Value, 400));
				_texturesUnitsBig.Add(u.Key, _art.Sprite("Units/Big/" + u.Value, 200));
			}

			_font = _content.Load<SpriteFont>("Fonts/Game");
			_fontDebug = _content.Load<SpriteFont>("Fonts/Debug");
			_fontPopup = _content.Load<SpriteFont>("Fonts/Popup");
			_fontLife = _art.Sprite("Fonts/Life");

			_popupLeft = _art.Sprite("Popup/Left");
			_popupLeftOn = _art.Sprite("Popup/LeftOn");
			_popupMid = _art.Sprite("Popup/Mid");
			_popupMidOn = _art.Sprite("Popup/MidOn");
			_popupRight = _art.Sprite("Popup/Right");
			_popupRightOn = _art.Sprite("Popup/RightOn");
			_star = _art.Sprite("Star");
			_shield = _art.Sprite("Shield");
			_flag = _art.Sprite("Flag");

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
			_art?.Dispose();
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

			// Between two people's turns with fog of war, the map stays hidden until the next one is ready (#186).
			// Escape is left to open the pause menu, which would show the map if it also lifted the cover.
			if (_handover.Waiting != null)
			{
				var keys = KeyboardTracker.Get();
				if (keys.NewPress() && !keys.Pressed(Keys.Escape) || MouseTracker.Get().Clicked(MouseButton.Left))
					_handover.Continue();
				return;
			}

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

			var gameOver = _session.CheckForGameOver();

			// Now that the units have stopped moving: save a person's turn as it starts, or
			// delete the save of a finished game, before the game over screen covers this one (#179).
			var autosaveProblem = _autosave.Update();
			if (autosaveProblem != null)
				ScreenManager.AddScreen(new MessageBoxScreen(autosaveProblem, false), ControllingPlayer);

			// Once the last move has finished animating, show who won.
			if (gameOver)
			{
				if (!_gameOverShown)
				{
					_gameOverShown = true;
					_board.CloseMenu();
					ScreenManager.AddScreen(new GameOverScreen(_session.GameOverMessage), ControllingPlayer);
				}
				return;
			}

			// A click with the context menu open is for the menu only, not for the map too.
			var mouse = MouseTracker.Get();
			var leftClicked = mouse.Clicked(MouseButton.Left);

			// Take back the last move, with the button or Ctrl+Z (#224)
			var keyboard = KeyboardTracker.Get();
			var onButton = leftClicked && TakeBackButton().Contains(mouse.Position);
			if (onButton || keyboard.NewPress(Keys.Z) && (keyboard.Pressed(Keys.LeftControl) || keyboard.Pressed(Keys.RightControl)))
			{
				if (onButton)
					leftClicked = false;
				if (_board.TakeBack())
					_hover.Update(_nullCursor, false); // the ranges it shows may be out of date
			}

			if (leftClicked && _board.Menu != null)
			{
				leftClicked = false;
				var entry = LayOutContextMenu().RowAt(mouse.Position);
				if (entry >= 0)
					ChooseMenuEntry(entry);
				else
					_board.LeftClick(_cursorPos); // beside the menu: closes it
			}

			// Update cursor position
			if (_board.Menu == null)
				UpdateCursor();

			// Right click: show a unit's attack range while held, or deselect
			if (!mouse.Pressed(MouseButton.Right))
				_board.RightRelease();
			else if (mouse.Clicked(MouseButton.Right))
				_board.RightClick(_cursorPos);

			// Tab / Shift+Tab: select the next / previous unit that can still act, and show it (#152)
			if (keyboard.NewPress(Keys.Tab)
				&& _board.SelectNextUnit(keyboard.Pressed(Keys.LeftShift) || keyboard.Pressed(Keys.RightShift)) is Unit next)
				_view.CentreOn(new Vector2((next.Position.X + 0.5f) * _gridWidth, (next.Position.Y + 0.5f) * _gridHeight));

			// Possible path to mouse
			if (_cursorPos != _nullCursor)
				_session.UpdateMovePath(_cursorPos);

			// Left click: select a unit, or open a menu
			if (leftClicked)
			{
				_board.LeftClick(_cursorPos);
				if (_board.Menu != null)
					ShowContextMenu();
			}

			// Move and attack ranges of the unit under the cursor (#94)
			_hover.Update(_cursorPos, _board.Menu == null && !_isAnimating && _board.RangeUnit == null);
		}


		/// <summary>The tile under the mouse, or none.</summary>
		private void UpdateCursor()
		{
			var tile = _view.TileAt(MouseTracker.Get().Position, new Point(_gridWidth, _gridHeight), new Point(_session.Width, _session.Height));
			_cursorPos = tile ?? _nullCursor;
		}

		/// <summary>Carries out a context menu entry, then shows its message and slides the unit if it moved.</summary>
		private void ChooseMenuEntry(int entry)
		{
			var (message, slide) = _board.Choose(entry);
			if (slide is UnitSlide moved)
			{
				StartSlide(moved, 1000);
				_isAnimating = true;
			}
			if (message != null)
				ScreenManager.AddScreen(new MessageBoxScreen(message, false), ControllingPlayer);
		}

		/// <summary>Slides a unit along the tiles it goes through (#148), the player's and the AI's alike.</summary>
		private void StartSlide(UnitSlide slide, int milliseconds)
		{
			_animations.Start(slide.Unit, slide.Path.Select(tile => _gridWidth * tile.ToVector2()).ToList(), milliseconds);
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
				ScreenManager.AddScreen(new PauseMenuScreen(_session, _terrains), ControllingPlayer);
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

			// Between two people's turns with fog of war, only who plays next (#186)
			if (_handover.Waiting is Player next)
			{
				DrawHandover(spriteBatch, string.Format(Strings.Fog_Handover, next.Number));
				return;
			}

			// What the player who is looking sees, under fog of war (#186)
			var fog = new BoardFog(_session);

			// The map, in world pixels
			_renderer.Begin(spriteBatch, _view);

			BoardRenderer.DrawTerrain(spriteBatch, _terrainSprites, _session.Terrains, _session.Buildings, _gridWidth, _gridHeight, fog.TintAt);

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
					if (_board.ShowsRange(x, y)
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

			BoardRenderer.DrawBuildings(spriteBatch, _session.Buildings, _texturesBuildings, _capturing, _gridWidth, _gridHeight, fog.TintAt);

			// Draw units
			foreach (var u in _session.Units.Where(fog.Shows))
			{
				// Where the unit is drawn: part way to its tile while it slides there.
				var at = _animations.DrawPosition(u, _gridWidth * u.Position.ToVector2());
				if (u == _session.SelectedUnit)
				{
					var texture = _texturesUnitsBig[u.Type];
					var pos = _gridWidth * u.Position.ToVector2() - new Vector2(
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
				_cursor.Draw(spriteBatch, 0.899f, _gridWidth * _cursorPos.ToVector2());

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
				var unitUnder = _session.UnitAt(_cursorPos) is Unit under && fog.Shows(under) ? under : null;
				var terrainUnder = _session.Terrains[_cursorPos.Y, _cursorPos.X];
				var buildingUnder = _session.Buildings[_cursorPos.Y, _cursorPos.X];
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
						3 * (unitUnder.Player.Version - 1),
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
				var money = MoneyLabel.For(_session.Players[i]);
				spriteBatch.DrawString(_font, money, topBar.Money[i] + Vector2.One, Color.Black, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.90f);
				spriteBatch.DrawString(_font, money, topBar.Money[i], Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.91f);
			}

			// What attacking the enemy under the cursor would do (#94)
			if (_session.ForecastAt(_cursorPos) is AttackForecast forecast)
			{
				var text = string.Format(Strings.Forecast_Attack, forecast.Dealt, forecast.Taken);
				var padding = new Point(4, 2);
				var size = _fontPopup.MeasureString(text).ToPoint() + padding + padding;
				var pos = _view.LabelAbove(_cursorPos, new Point(_gridWidth, _gridHeight), size, graphics.Viewport.Bounds);
				spriteBatch.Draw(Color2Texture2D(Color.Black), new Rectangle(pos, size), null, new Color(1, 1, 1, 0.8f), 0f, Vector2.Zero, SpriteEffects.None, 0.93f);
				spriteBatch.DrawString(_fontPopup, text, (pos + padding).ToVector2(), Color.White, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.935f);
			}

			// Context menu (popup), at screen size next to where it was opened
			if (_board.Menu != null)
			{
				var layout = LayOutContextMenu();
				var rowUnderMouse = layout.RowAt(MouseTracker.Get().Position);
				for (var i = 0; i < _contextMenuLabels.Count; ++i)
					DrawPopupRow(spriteBatch, _contextMenuLabels[i], layout.Position.ToVector2() + new Vector2(0, ContextMenuLayout.RowHeight * i),
						layout.MiddleWidth, i == rowUnderMouse, 1);
			}

			// The button to take back the last move (#224), faint when there is none
			var button = TakeBackButton();
			DrawPopupRow(spriteBatch, Strings.Hud_TakeBack, button.Location.ToVector2(), button.Width - _popupLeft.Width - _popupRight.Width,
				_session.CanTakeBack && button.Contains(MouseTracker.Get().Position), _session.CanTakeBack ? 1 : 0.4f);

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
				_session.Players.Select(p => _font.MeasureString(MoneyLabel.For(p)).X).ToArray(),
				_font.LineSpacing);
			_view.Fit(HudLayout.MapArea(viewport.Bounds, topBar.Height, HudLayout.BottomBarHeight));
			return topBar;
		}

		/// <summary>Places the open context menu next to where it was opened, inside the window.</summary>
		private ContextMenuLayout LayOutContextMenu() =>
			new ContextMenuLayout(
				_view.WorldToScreen(_contextMenuAnchor).ToPoint(),
				_contextMenuLabelWidths,
				_popupLeft.Width + _popupRight.Width,
				ScreenManager.GraphicsDevice.Viewport.Bounds);

		/// <summary>Draws only a line in the middle of a black window, so the map can't be seen.</summary>
		private void DrawHandover(SpriteBatch spriteBatch, string text)
		{
			var viewport = ScreenManager.GraphicsDevice.Viewport;
			ScreenManager.GraphicsDevice.Clear(Color.Black);
			var at = new Vector2((float)Math.Floor((viewport.Width - _font.MeasureString(text).X) / 2), (float)Math.Floor((viewport.Height - _font.LineSpacing) / 2f));
			spriteBatch.Begin();
			spriteBatch.DrawString(_font, text, at, Color.White);
			spriteBatch.End();
			if (TransitionPosition > 0 || _pauseAlpha > 0)
				ScreenManager.FadeBackBufferToBlack(MathHelper.Lerp(1f - TransitionAlpha, 1f, _pauseAlpha / 2));
		}

		/// <summary>Where the button to take back the last move is, in the bottom bar.</summary>
		private Rectangle TakeBackButton() =>
			HudLayout.BottomButton(
				ScreenManager.GraphicsDevice.Viewport.Bounds,
				_popupLeft.Width + (int)Math.Ceiling(_fontPopup.MeasureString(Strings.Hud_TakeBack).X) + _popupRight.Width,
				ContextMenuLayout.RowHeight);

		/// <summary>Draws an entry of the context menu, or a button that looks like one.</summary>
		/// <param name="spriteBatch">Where to draw it.</param>
		/// <param name="text">Its text.</param>
		/// <param name="position">Its top left corner.</param>
		/// <param name="middleWidth">Its width without its two ends.</param>
		/// <param name="on">Whether the mouse is on it.</param>
		/// <param name="opacity">From 0, invisible, to 1.</param>
		private void DrawPopupRow(SpriteBatch spriteBatch, string text, Vector2 position, int middleWidth, bool on, float opacity)
		{
			var layer = on ? 0.941f : 0.94f;
			var white = Color.White * opacity;
			(on ? _popupLeftOn : _popupLeft).Draw(spriteBatch, layer, position, color: white);
			for (var i = 0; i < middleWidth; ++i)
				(on ? _popupMidOn : _popupMid).Draw(spriteBatch, layer, position + new Vector2(_popupLeft.Width + i, 0), color: white);
			(on ? _popupRightOn : _popupRight).Draw(spriteBatch, layer, position + new Vector2(_popupLeft.Width + middleWidth, 0), color: white);
			spriteBatch.DrawString(_fontPopup, text, position + new Vector2(9, 3), Color.Black * opacity, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.95f);
			spriteBatch.DrawString(_fontPopup, text, position + new Vector2(8, 2), white, 0f, Vector2.Zero, 1.0f, SpriteEffects.None, 0.96f);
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

		/// <summary>Shows the context menu that has just opened at the mouse position.</summary>
		private void ShowContextMenu()
		{
			_contextMenuLabels = ContextMenuLabels.For(_board.Menu, _session.ReadyUnits.Count);
			_contextMenuLabelWidths = _contextMenuLabels.Select(l => (int)_fontPopup.MeasureString(l).X).ToArray();
			_contextMenuAnchor = _view.ScreenToWorld(MouseTracker.Get().Position);
		}
	}
}
