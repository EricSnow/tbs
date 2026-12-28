using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TBS.Core.Maps;
using TBS.UI.Layout;
using TBS.UI.Rendering;

namespace TBS.UI.Screens
{
	/// <summary>
	/// Draws a map so it fills the space chosen by a <see cref="BoardView"/>, for
	/// both the battle screen and the map editor.
	/// </summary>
	/// <remarks>
	/// The visible part of the map is drawn in world pixels into a buffer at the
	/// view's whole-number <see cref="BoardView.RenderScale"/> with point sampling,
	/// so every map pixel becomes a sharp block. <see cref="Present"/> then resizes
	/// that buffer to the window with linear filtering, which only ever shrinks it
	/// slightly, so edges stay crisp at any scale.
	/// </remarks>
	internal sealed class BoardRenderer : IDisposable
	{
		private readonly GraphicsDevice _device;
		private RenderTarget2D _target;

		public BoardRenderer(GraphicsDevice device)
		{
			_device = device;
		}

		/// <summary>
		/// Starts drawing the map. Positions are in world pixels; the camera and
		/// scale are applied for you. Call before drawing anything else this frame,
		/// because switching buffers discards what was already on screen.
		/// </summary>
		public void Begin(SpriteBatch spriteBatch, BoardView view)
		{
			var size = view.RenderTargetSize;
			if (_target == null || _target.IsDisposed || _target.Width != size.X || _target.Height != size.Y)
			{
				_target?.Dispose();
				_target = new RenderTarget2D(_device, size.X, size.Y);
			}

			_device.SetRenderTarget(_target);
			_device.Clear(Color.Transparent);
			spriteBatch.Begin(SpriteSortMode.FrontToBack, BlendState.AlphaBlend, SamplerState.PointClamp,
				null, null, null, view.RenderTransform);
		}

		/// <summary>Finishes drawing the map and switches back to the window.</summary>
		public void End(SpriteBatch spriteBatch)
		{
			spriteBatch.End();
			_device.SetRenderTarget(null);
		}

		/// <summary>
		/// Draws the finished map at its place on screen. Call inside a
		/// <c>SpriteBatch.Begin</c> that uses <see cref="SamplerState.LinearClamp"/>.
		/// </summary>
		public void Present(SpriteBatch spriteBatch, BoardView view, float layer)
		{
			if (_target == null)
				return;
			spriteBatch.Draw(_target, view.Destination, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, layer);
		}

		public void Dispose()
		{
			_target?.Dispose();
			_target = null;
		}

		/// <summary>
		/// The world bounds of a map, grown by the tallest and widest sprites that
		/// can be drawn on it.
		/// </summary>
		public static Rectangle WorldFor(int mapWidth, int mapHeight, Point tileSize, IEnumerable<Sprite> sprites)
		{
			var all = sprites.ToList();
			return BoardView.WorldFor(new Point(mapWidth, mapHeight), tileSize,
				all.Max(s => s.Height), all.Max(s => s.Width));
		}

		/// <summary>
		/// Draws terrain, roads and bridges in world pixels. See-through terrain
		/// (roads, bridges, mist) is drawn over what shows through it
		/// (<see cref="TerrainSprites.UnderlayFor"/>), unless a building covers it.
		/// </summary>
		/// <param name="tint">The colour to draw each tile with, such as darker for fog of war (#186); white if null.</param>
		public static void DrawTerrain(SpriteBatch spriteBatch, TerrainSprites sprites, Terrain[,] map, Building[,] buildings, int gridWidth, int gridHeight,
			Func<Point, Color> tint = null)
		{
			var height = map.GetLength(0);
			var width = map.GetLength(1);
			for (var y = 0; y < height; ++y)
				for (var x = 0; x < width; ++x)
				{
					var terrain = map[y, x];
					var sprite = sprites.For(terrain);
					var underlay = TerrainSprites.UnderlayFor(terrain.Type);
					var tex = underlay == null ? sprite : sprites.For(underlay);
					var number = 0;
					if (terrain.Type == "Sea" || terrain.Type == "BridgeSea")
						number = (y > 0 && !map[y - 1, x].IsSea() ? 8 : 0)
								 + (x < width - 1 && !map[y, x + 1].IsSea() ? 4 : 0)
								 + (y < height - 1 && !map[y + 1, x].IsSea() ? 2 : 0)
								 + (x > 0 && !map[y, x - 1].IsSea() ? 1 : 0);
					else if (terrain.Type == "River" || terrain.Type == "BridgeRiver")
						number = (y > 0 && !map[y - 1, x].IsRiver() ? 8 : 0)
								 + (x < width - 1 && !map[y, x + 1].IsRiver() ? 4 : 0)
								 + (y < height - 1 && !map[y + 1, x].IsRiver() ? 2 : 0)
								 + (x > 0 && !map[y, x - 1].IsRiver() ? 1 : 0);
					var position = new Vector2(gridWidth * x, gridHeight * y + gridHeight - sprite.Height);
					var colour = tint?.Invoke(new Point(x, y)) ?? Color.White;
					tex.Draw(spriteBatch, y / 100f + 0.1f, position, number, colour);
					if (underlay != null && buildings[y, x] == null)
						sprite.Draw(
							spriteBatch,
							y / 100f + 0.101f,
							position,
							terrain.Type == "Road" || terrain.Type == "BridgeSea" || terrain.Type == "BridgeRiver"
								? (y > 0 && !map[y - 1, x].IsRoad() ? 8 : 0)
								  + (x < width - 1 && !map[y, x + 1].IsRoad() ? 4 : 0)
								  + (y < height - 1 && !map[y + 1, x].IsRoad() ? 2 : 0)
								  + (x > 0 && !map[y, x - 1].IsRoad() ? 1 : 0)
								: 0,
							colour);
				}
		}

		/// <summary>Draws buildings, centred on their tile, and their capture marker, in world pixels.</summary>
		/// <param name="tint">The colour to draw each building with, such as darker for fog of war (#186); white if null.</param>
		public static void DrawBuildings(SpriteBatch spriteBatch, Building[,] buildings, IDictionary<BuildingType, Sprite> textures, Sprite capturing, int gridWidth, int gridHeight,
			Func<Point, Color> tint = null)
		{
			for (var y = 0; y < buildings.GetLength(0); ++y)
				for (var x = 0; x < buildings.GetLength(1); ++x)
				{
					var building = buildings[y, x];
					if (building == null)
						continue;
					var texture = textures[building.Type];
					var pos = new Vector2(
						gridWidth * x + (int)Math.Floor((double)(gridWidth + texture.Width) / 2) - gridWidth,
						gridHeight * y - texture.Height + gridHeight);
					texture.Draw(spriteBatch, y / 100f + 0.103f, pos, building.Player == null ? 0 : building.Player.Version,
						tint?.Invoke(new Point(x, y)) ?? Color.White);
					if (building.Neutralized)
						capturing.Draw(spriteBatch, 0.91f, pos + new Vector2(0, texture.Height - 8));
				}
		}
	}
}
