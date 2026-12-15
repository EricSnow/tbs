using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TBS.Core.Editor;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Units;
using TBS.UI.Input;
using TBS.UI.Layout;
using TBS.UI.Rendering;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// The map editor: the map, fitted above a tool palette. Click or drag on the
	/// map to apply the selected tool; Esc opens the editor menu.
	/// </summary>
	/// <remarks>
	/// The <see cref="MapDocument"/> is the map being edited; after each change a
	/// <see cref="Map"/> is rebuilt from it for drawing. Editing rules live in
	/// <see cref="MapDocument"/> and <see cref="EditorTools"/>, the layout in
	/// <see cref="EditorPalette"/>; this screen only draws and wires input.
	/// </remarks>
	internal class MapEditorScreen : GameScreen
	{
		private const int CameraSpeed = 5;

		private readonly ILoggerFactory _logging;
		private readonly string[] _unitTypes;

		/// <summary>The name the map was opened or last saved under: its file name until a renamed map is saved.</summary>
		private string _mapName;
		private readonly Terrain[] _terrains;
		private TerrainSprites _terrainSprites;
		private readonly MapDocument _document;
		private readonly UnitCatalog _units;
		private readonly EditorTools _tools;
		private Map _map;

		private ContentManager _content;
		private float _pauseAlpha;
		private int _gridWidth, _gridHeight;
		private Texture2D _backgroundTexture, _white;
		private Sprite _cursor, _capturing, _fontLife;
		private SpriteFont _font;
		private readonly Dictionary<BuildingType, Sprite> _texturesBuildings = new Dictionary<BuildingType, Sprite>();
		private readonly Dictionary<string, Sprite> _texturesUnitsPreview = new Dictionary<string, Sprite>();
		private UnitSheets _unitSheets;
		private BoardView _view;
		private BoardRenderer _renderer;
		private EditorPalette _palette;
		private Point? _cursorTile;

		public MapEditorScreen(ILoggerFactory logging, string mapName)
		{
			_logging = logging;
			TransitionOnTime = TimeSpan.FromSeconds(1.5);
			TransitionOffTime = TimeSpan.FromSeconds(0.5);

			_units = UnitCatalog.Load();
			_tools = new EditorTools(_units);
			_unitTypes = _units.Types.OrderBy(k => k, StringComparer.Ordinal).ToArray();

			_mapName = mapName;
			_terrains = GameData.CreateTerrains();
			_map = new MapStore(logging.CreateLogger<MapStore>()).Load(mapName, _terrains, _units, CreatePlayer);
			_document = MapDocument.FromMap(_map, _terrains);
			_document.UseFileNameAsTitle(mapName);
		}

		private static Player CreatePlayer(int index, int colour) => new Player(index + 1, colour);

		/// <summary>Load graphics content.</summary>
		public override void LoadContent()
		{
			if (_content == null)
				_content = new ContentManager(ScreenManager.Game.Services, "Content");

			_backgroundTexture = _content.Load<Texture2D>("Menu/Background");
			_cursor = new Sprite(_content.Load<Texture2D>("Terrains/Medium/Cursor"), 1, 2);
			_capturing = new Sprite(_content.Load<Texture2D>("Capturing"));
			_white = new Texture2D(ScreenManager.GraphicsDevice, 1, 1);
			_white.SetData(new[] { Color.White });

			_terrainSprites = TerrainSprites.Load(_content);
			_gridWidth = _terrainSprites.TileSize.X;
			_gridHeight = _terrainSprites.TileSize.Y;

			foreach (var type in GameData.BuildingTypes)
				_texturesBuildings.Add(type, new Sprite(_content.Load<Texture2D>("Buildings/" + type), 6, 4));

			_unitSheets = new UnitSheets(ScreenManager.GraphicsDevice);
			foreach (var u in UnitSpriteFiles.Names)
				// Unit sheets have colours 1 and 2; add the other player colours (see UnitColours).
				_texturesUnitsPreview.Add(u.Key, new Sprite(_unitSheets.WithAllColours(_content.Load<Texture2D>("Units/Preview/" + u.Value), 1), UnitColours.Count, 3, 400));

			_font = _content.Load<SpriteFont>("Fonts/Popup");
			_fontLife = new Sprite(_content.Load<Texture2D>("Fonts/Life"), 12);

			_renderer = new BoardRenderer(ScreenManager.GraphicsDevice);
			CreateView();
			Layout();

			GC.Collect();
			ScreenManager.Game.ResetElapsedTime();
		}

		/// <summary>Unload graphics content.</summary>
		public override void UnloadContent()
		{
			_renderer?.Dispose();
			_unitSheets?.Dispose();
			_white?.Dispose();
			_content.Unload();
		}

		/// <summary>Makes a view for the map's current size (again after resizing).</summary>
		private void CreateView()
		{
			_view = new BoardView(BoardRenderer.WorldFor(_document.Width, _document.Height, new Point(_gridWidth, _gridHeight),
				_terrainSprites.All
					.Concat(_texturesBuildings.Values)
					.Concat(_texturesUnitsPreview.Values)));
		}

		/// <summary>The map being edited, for the editor's menus.</summary>
		internal MapDocument Document => _document;

		/// <summary>The name the map was opened or last saved under, which a rename may keep (another map can't have it).</summary>
		internal string SavedName => _mapName;

		/// <summary>Called by the editor's menus after they change the document.</summary>
		internal void DocumentChanged() => Rebuild();

		/// <summary>Redraws the map from the document after a change.</summary>
		private void Rebuild()
		{
			var resized = _map.Width != _document.Width || _map.Height != _document.Height;
			_map = _document.ToMap(_terrains, CreatePlayer);
			if (resized)
				CreateView();
		}

		// ---- Palette ----

		private static string[] TabLabels => new[] { Strings.Editor_TabTerrain, Strings.Editor_TabBuildings, Strings.Editor_TabUnits, Strings.Editor_TabErase };

		private int ItemCount(EditorTool tool)
		{
			switch (tool)
			{
				case EditorTool.Terrain: return _terrains.Length;
				case EditorTool.Building: return GameData.BuildingTypes.Length;
				case EditorTool.Unit: return _unitTypes.Length;
				default: return 0;
			}
		}

		private int SelectedItem
		{
			get
			{
				switch (_tools.Tool)
				{
					case EditorTool.Terrain: return _tools.Terrain;
					case EditorTool.Building: return (int)_tools.Building;
					case EditorTool.Unit: return Array.IndexOf(_unitTypes, _tools.Unit);
					default: return -1;
				}
			}
		}

		private void SelectItem(int index)
		{
			switch (_tools.Tool)
			{
				case EditorTool.Terrain: _tools.Terrain = index; break;
				case EditorTool.Building: _tools.Building = GameData.BuildingTypes[index]; break;
				case EditorTool.Unit: _tools.Unit = _unitTypes[index]; break;
			}
		}

		private string ItemName(int index)
		{
			switch (_tools.Tool)
			{
				case EditorTool.Terrain: return DisplayNames.Terrain(_terrains[index].Type);
				case EditorTool.Building: return DisplayNames.Building(GameData.BuildingTypes[index]);
				case EditorTool.Unit: return DisplayNames.Unit(_unitTypes[index]);
				default: return string.Empty;
			}
		}

		private string OwnerText
		{
			get
			{
				var owner = Math.Min(_tools.Owner, _document.PlayerCount);
				if (_tools.Tool == EditorTool.Unit)
					owner = Math.Max(1, owner);
				return string.Format(Strings.Editor_Owner, owner == 0 ? Strings.Editor_Neutral : string.Format(Strings.Editor_Player, owner));
			}
		}

		private string LifeText => string.Format(Strings.Editor_Life, _tools.Life);

		/// <summary>Lays out the palette for the window and fits the map above it.</summary>
		private void Layout()
		{
			var window = ScreenManager.GraphicsDevice.Viewport.Bounds;
			var mostItems = Enum.GetValues(typeof(EditorTool)).Cast<EditorTool>().Max(ItemCount);
			_palette = EditorPalette.Layout(
				window,
				TabLabels.Select(t => _font.MeasureString(t).X).ToArray(),
				_font.MeasureString(string.Format(Strings.Editor_Owner, Strings.Editor_Neutral)).X,
				_font.MeasureString(string.Format(Strings.Editor_Life, MapDocument.MaxLife)).X,
				_font.LineSpacing + 4,
				ItemCount(_tools.Tool),
				mostItems);
			_view.Fit(_palette.MapArea(window));
		}

		// ---- Update and input ----

		public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
		{
			base.Update(gameTime, otherScreenHasFocus, false);

			// Gradually fade in or out depending on whether we are covered by a menu.
			_pauseAlpha = coveredByOtherScreen
				? Math.Min(_pauseAlpha + 1f / 32, 1)
				: Math.Max(_pauseAlpha - 1f / 32, 0);

			if (!IsActive)
			{
				_tools.EndStroke();
				return;
			}

			// The window may have been resized, or the tool changed.
			Layout();

			_terrainSprites.Update(gameTime);
			foreach (var sprite in _texturesBuildings.Values.Concat(_texturesUnitsPreview.Values))
				sprite.Update(gameTime);
			_cursor.Update(gameTime);

			var mouse = MouseTracker.Get();
			_cursorTile = _view.TileAt(mouse.Position, new Point(_gridWidth, _gridHeight), new Point(_document.Width, _document.Height));

			// Palette: clicks only (no dragging across buttons)
			var (hit, index) = _palette.HitTest(mouse.Position);
			if (hit != PaletteHit.None && !_tools.IsStroking)
			{
				if (mouse.Clicked(MouseButton.Left))
					PaletteClicked(hit, index, false);
				else if (mouse.Clicked(MouseButton.Right))
					PaletteClicked(hit, index, true);
				return;
			}

			// Map: press and drag to apply the tool
			if (mouse.Pressed(MouseButton.Left) && (_tools.IsStroking || mouse.Clicked(MouseButton.Left)))
			{
				if (_cursorTile.HasValue && _tools.Stroke(_document, _cursorTile.Value))
					Rebuild();
			}
			else
				_tools.EndStroke();
		}

		private void PaletteClicked(PaletteHit hit, int index, bool right)
		{
			switch (hit)
			{
				case PaletteHit.Tab:
					_tools.Tool = (EditorTool)index;
					break;
				case PaletteHit.Item:
					SelectItem(index);
					break;
				case PaletteHit.Owner:
					_tools.NextOwner(_document.PlayerCount);
					break;
				case PaletteHit.Life when _tools.Tool == EditorTool.Unit:
					// Left lowers, right raises; both wrap around.
					_tools.Life = right
						? (_tools.Life >= MapDocument.MaxLife ? MapDocument.MinLife : _tools.Life + 1)
						: (_tools.Life <= MapDocument.MinLife ? MapDocument.MaxLife : _tools.Life - 1);
					break;
			}
		}

		public override void HandleInput(InputState input)
		{
			if (input == null)
				throw new ArgumentNullException(nameof(input));

			if (input.IsPauseGame(ControllingPlayer))
			{
				_tools.EndStroke();
				ScreenManager.AddScreen(new MapEditorPauseScreen(this), ControllingPlayer);
				return;
			}

			// Camera movement (only scrolls when the map is too big to show whole)
			var movement = Vector2.Zero;
			if (KeyboardTracker.Get().Pressed(Keys.Left))
				movement.X--;
			if (KeyboardTracker.Get().Pressed(Keys.Right))
				movement.X++;
			if (KeyboardTracker.Get().Pressed(Keys.Up))
				movement.Y--;
			if (KeyboardTracker.Get().Pressed(Keys.Down))
				movement.Y++;
			_view.Scroll(movement * CameraSpeed);
		}

		// ---- Saving and quitting ----

		/// <summary>
		/// Saves the map after checking it: errors are shown and stop the save,
		/// warnings ask first.
		/// </summary>
		internal void Save(PlayerIndex playerIndex)
		{
			var problems = MapChecks.Check(_document, _terrains);
			var errors = problems.Where(p => p.Severity == MapProblemSeverity.Error).Select(p => p.Message).ToList();
			if (errors.Count > 0)
			{
				ScreenManager.AddScreen(new MessageBoxScreen(Strings.Editor_CannotSave + "\n" + string.Join("\n", errors), false), playerIndex);
				return;
			}

			var warnings = problems.Where(p => p.Severity == MapProblemSeverity.Warning).Select(p => p.Message).ToList();
			if (warnings.Count == 0)
			{
				WriteMap(playerIndex);
				return;
			}

			var confirm = new MessageBoxScreen(string.Join("\n", warnings) + "\n" + Strings.Editor_SaveAnyway);
			confirm.Accepted += (sender, e) => WriteMap(e.PlayerIndex);
			ScreenManager.AddScreen(confirm, playerIndex);
		}

		private void WriteMap(PlayerIndex playerIndex)
		{
			bool oldFileDeleted;
			try
			{
				oldFileDeleted = new MapStore(_logging.CreateLogger<MapStore>()).Save(_document.Name, _document.ToLines(), _terrains, _units, _mapName);
			}
			catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException || e is System.IO.InvalidDataException)
			{
				_logging.CreateLogger<MapEditorScreen>().LogWarning(e, "The map {Map} couldn't be saved", _document.Name);
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Editor_SaveFailed, e.Message), false), playerIndex);
				return;
			}

			var previousName = _mapName;
			_mapName = _document.Name;
			_document.MarkSaved();
			ScreenManager.AddScreen(new MessageBoxScreen(
				oldFileDeleted ? Strings.Editor_Saved : string.Format(Strings.Editor_SavedOldFileKept, _mapName, previousName), false), playerIndex);
		}

		/// <summary>
		/// Leaves the editor for the map editor menu, asking first when there are
		/// unsaved changes.
		/// </summary>
		internal void Quit(PlayerIndex playerIndex)
		{
			if (!_document.HasUnsavedChanges)
			{
				LeaveEditor();
				return;
			}

			var confirm = new MessageBoxScreen(Strings.Editor_ConfirmQuit);
			confirm.Accepted += (sender, e) => LeaveEditor();
			ScreenManager.AddScreen(confirm, playerIndex);
		}

		private void LeaveEditor()
		{
			LoadingScreen.Load(ScreenManager, false, null, new BackgroundScreen(), new MainMenuScreen(), new MapEditorMenuScreen());
		}

		// ---- Drawing ----

		/// <summary>Draws the map, scaled to fill the space above the palette, then the palette.</summary>
		public override void Draw(GameTime gameTime)
		{
			var graphics = ScreenManager.GraphicsDevice;
			var spriteBatch = ScreenManager.SpriteBatch;
			Layout();

			// The map, in world pixels
			_renderer.Begin(spriteBatch, _view);
			BoardRenderer.DrawTerrain(spriteBatch, _terrainSprites, _map.Terrains, _map.Buildings, _gridWidth, _gridHeight);
			BoardRenderer.DrawBuildings(spriteBatch, _map.Buildings, _texturesBuildings, _capturing, _gridWidth, _gridHeight);
			foreach (var u in _map.Units)
			{
				_texturesUnitsPreview[u.Type].Draw(
					spriteBatch,
					u.Position.Y / 100f + 0.106f,
					_gridWidth * u.Position.ToVector2(),
					u.Player.Version - 1,
					Color.White,
					u.Player.Number == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
				if (u.Life <= 90)
					_fontLife.Draw(spriteBatch, 0.91f, _gridWidth * u.Position.ToVector2() + new Vector2(_gridWidth - 8, _gridHeight - 8), (int)Math.Ceiling((double)u.Life / 10));

				// How many units are aboard, opposite the life, as in the game (#48)
				var aboard = _document.CargoAt(u.Position).Count;
				if (aboard > 0)
					_fontLife.Draw(spriteBatch, 0.91f, _gridWidth * u.Position.ToVector2() + new Vector2(0, _gridHeight - 8), Math.Min(aboard, 9), Color.Gold);
			}
			if (_cursorTile.HasValue)
				_cursor.Draw(spriteBatch, 0.899f, new Vector2(_cursorTile.Value.X * _gridWidth, _cursorTile.Value.Y * _gridHeight));
			_renderer.End(spriteBatch);

			// The window: background, the map, and the palette at screen size
			graphics.Clear(ClearOptions.Target, Color.CornflowerBlue, 0, 0);
			spriteBatch.Begin(SpriteSortMode.FrontToBack, BlendState.AlphaBlend, SamplerState.LinearClamp);
			spriteBatch.Draw(_backgroundTexture, graphics.Viewport.Bounds, Color.White);
			_renderer.Present(spriteBatch, _view, 0.05f);
			DrawPalette(spriteBatch);
			spriteBatch.End();

			// If the editor is transitioning on or off, fade it out to black.
			if (TransitionPosition > 0 || _pauseAlpha > 0)
				ScreenManager.FadeBackBufferToBlack(MathHelper.Lerp(1f - TransitionAlpha, 1f, _pauseAlpha / 2));
		}

		private void Box(SpriteBatch spriteBatch, Rectangle rectangle, Color color, float layer) =>
			spriteBatch.Draw(_white, rectangle, null, color, 0f, Vector2.Zero, SpriteEffects.None, layer);

		private void Text(SpriteBatch spriteBatch, string text, Vector2 position, float layer)
		{
			spriteBatch.DrawString(_font, text, position + Vector2.One, Color.Black, 0f, Vector2.Zero, 1f, SpriteEffects.None, layer);
			spriteBatch.DrawString(_font, text, position, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, layer + 0.001f);
		}

		private void Button(SpriteBatch spriteBatch, Rectangle rectangle, string label, bool selected, bool hovered)
		{
			Box(spriteBatch, rectangle, selected ? new Color(255, 255, 255, 140) : new Color(0, 0, 0, hovered ? 140 : 90), 0.86f);
			Text(spriteBatch, label, new Vector2(rectangle.X + EditorPalette.Gap, rectangle.Y + 2), 0.9f);
		}

		private void DrawPalette(SpriteBatch spriteBatch)
		{
			var mouse = MouseTracker.Get().Position;
			var (hit, hitIndex) = _palette.HitTest(mouse);
			Box(spriteBatch, _palette.Bar, new Color(0, 0, 0, 0.45f), 0.85f);

			var labels = TabLabels;
			for (var i = 0; i < labels.Length; ++i)
				Button(spriteBatch, _palette.Tabs[i], labels[i], (int)_tools.Tool == i, hit == PaletteHit.Tab && hitIndex == i);
			if (_tools.Tool != EditorTool.Erase)
				Button(spriteBatch, _palette.Owner, OwnerText, false, hit == PaletteHit.Owner);
			if (_tools.Tool == EditorTool.Unit)
				Button(spriteBatch, _palette.Life, LifeText, false, hit == PaletteHit.Life);

			// The hovered item's name, or what the hovered carrier holds (#48), otherwise
			// the map's name (with * when there are unsaved changes)
			var caption = hit == PaletteHit.Item
				? ItemName(hitIndex)
				: (hit == PaletteHit.None && _cursorTile.HasValue ? CargoCaption.For(_document, _cursorTile.Value) : null)
					?? _document.Name + (_document.HasUnsavedChanges ? " *" : string.Empty);
			var lastTab = _palette.Tabs[_palette.Tabs.Length - 1];
			Text(spriteBatch, caption, new Vector2(lastTab.Right + 3 * EditorPalette.Gap, lastTab.Y + 2), 0.9f);

			var selected = SelectedItem;
			for (var i = 0; i < _palette.Items.Length; ++i)
			{
				var cell = _palette.Items[i];
				Box(spriteBatch, cell, i == selected ? new Color(255, 255, 255, 140) : new Color(0, 0, 0, hit == PaletteHit.Item && hitIndex == i ? 140 : 70), 0.86f);
				DrawItemIcon(spriteBatch, i, cell);
			}
		}

		private void DrawItemIcon(SpriteBatch spriteBatch, int index, Rectangle cell)
		{
			var owner = Math.Min(_tools.Owner, _document.PlayerCount);
			switch (_tools.Tool)
			{
				case EditorTool.Terrain:
				{
					var sprite = _terrainSprites.For(_terrains[index]);
					var position = BottomCentre(cell, sprite);
					// Roads, bridges and mist are drawn over what shows through them, as on the map.
					var underlay = TerrainSprites.UnderlayFor(_terrains[index].Type);
					if (underlay != null)
						_terrainSprites.For(underlay).Draw(spriteBatch, 0.87f, position, 0);
					sprite.Draw(spriteBatch, 0.875f, position, 0);
					break;
				}
				case EditorTool.Building:
				{
					var sprite = _texturesBuildings[GameData.BuildingTypes[index]];
					sprite.Draw(spriteBatch, 0.87f, BottomCentre(cell, sprite), owner == 0 ? 0 : _document.PlayerColours[owner - 1]);
					break;
				}
				case EditorTool.Unit:
				{
					var sprite = _texturesUnitsPreview[_unitTypes[index]];
					sprite.Draw(spriteBatch, 0.87f, BottomCentre(cell, sprite), _document.PlayerColours[Math.Max(1, owner) - 1] - 1);
					break;
				}
			}
		}

		private static Vector2 BottomCentre(Rectangle cell, Sprite sprite) =>
			new Vector2(cell.X + (cell.Width - sprite.Width) / 2, cell.Bottom - 2 - sprite.Height);
	}
}
