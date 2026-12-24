using System;
using Microsoft.Xna.Framework;

namespace TBS.UI.Layout
{
	/// <summary>
	/// How the battle map is placed on screen: the scale that fills the space
	/// available, where the map is drawn, which part of it is visible (the camera)
	/// and the conversions between screen pixels and map ("world") pixels.
	/// </summary>
	/// <remarks>
	/// The map is scaled up to fill the area, keeping its proportions, and centred.
	/// It is never shrunk below 1:1; a map that doesn't fit at 1:1 can be scrolled,
	/// and the camera is kept within the map's edges. The map is rendered at
	/// <see cref="RenderScale"/> (a whole number) and then resized to
	/// <see cref="Scale"/>, so the pixel art stays sharp at any window size.
	/// </remarks>
	internal sealed class BoardView
	{
		/// <summary>The smallest scale; larger maps scroll instead.</summary>
		public const float MinimumScale = 1f;

		private Vector2 _camera;

		/// <param name="world">
		/// The map's bounds in world pixels. Usually (0, 0, width, height) of the
		/// tile grid, grown by any sprites that stick out past the edge tiles.
		/// </param>
		public BoardView(Rectangle world)
		{
			if (world.Width <= 0 || world.Height <= 0)
				throw new ArgumentOutOfRangeException(nameof(world), "The map must have a size.");
			World = world;
			_camera = new Vector2(world.X, world.Y);
			Fit(new Rectangle(0, 0, world.Width, world.Height));
		}

		/// <summary>The map's bounds in world pixels.</summary>
		public Rectangle World { get; }

		/// <summary>The screen area the map may use.</summary>
		public Rectangle Area { get; private set; }

		/// <summary>Screen pixels per world pixel.</summary>
		public float Scale { get; private set; }

		/// <summary>The whole-number scale the map is rendered at before being resized to <see cref="Scale"/>.</summary>
		public int RenderScale => Math.Max(1, (int)Math.Ceiling(Scale - 0.0001f));

		/// <summary>Size of the visible part of the map, in world pixels.</summary>
		public Point VisibleSize { get; private set; }

		/// <summary>Where the visible part of the map is drawn on screen.</summary>
		public Rectangle Destination { get; private set; }

		/// <summary>The world pixel shown at the top-left of <see cref="Destination"/>, in whole pixels.</summary>
		public Point Camera => new Point((int)Math.Round(_camera.X), (int)Math.Round(_camera.Y));

		/// <summary>Whether part of the map is out of view, so the camera can move.</summary>
		public bool CanScroll => VisibleSize.X < World.Width || VisibleSize.Y < World.Height;

		/// <summary>Size of the buffer the visible map is rendered into, in pixels.</summary>
		public Point RenderTargetSize => new Point(VisibleSize.X * RenderScale, VisibleSize.Y * RenderScale);

		/// <summary>
		/// Fits the map into a screen area: picks the scale, centres the map and
		/// keeps the camera inside the map.
		/// </summary>
		public void Fit(Rectangle area)
		{
			area.Width = Math.Max(1, area.Width);
			area.Height = Math.Max(1, area.Height);
			Area = area;

			var fit = Math.Min((float)area.Width / World.Width, (float)area.Height / World.Height);
			Scale = Math.Max(MinimumScale, fit);
			VisibleSize = new Point(
				Math.Min(World.Width, (int)Math.Floor(area.Width / Scale + 0.0001f)),
				Math.Min(World.Height, (int)Math.Floor(area.Height / Scale + 0.0001f)));

			var size = new Point(
				Math.Min(area.Width, (int)Math.Round(VisibleSize.X * Scale)),
				Math.Min(area.Height, (int)Math.Round(VisibleSize.Y * Scale)));
			Destination = new Rectangle(
				area.X + (area.Width - size.X) / 2,
				area.Y + (area.Height - size.Y) / 2,
				size.X,
				size.Y);

			ClampCamera();
		}

		/// <summary>Moves the camera by a number of screen pixels, staying inside the map.</summary>
		public void Scroll(Vector2 screenPixels)
		{
			_camera += screenPixels / Scale;
			ClampCamera();
		}

		/// <summary>Puts the camera at a world position (its top-left), staying inside the map.</summary>
		public void MoveCameraTo(Vector2 world)
		{
			_camera = world;
			ClampCamera();
		}

		/// <summary>
		/// Moves the camera so a world position is in the middle of the view (#152), as far as the
		/// map's edges allow. A map that fits the view doesn't move.
		/// </summary>
		public void CentreOn(Vector2 world) => MoveCameraTo(world - VisibleSize.ToVector2() / 2);

		private void ClampCamera()
		{
			_camera.X = MathHelper.Clamp(_camera.X, World.Left, World.Right - VisibleSize.X);
			_camera.Y = MathHelper.Clamp(_camera.Y, World.Top, World.Bottom - VisibleSize.Y);
		}

		public Vector2 ScreenToWorld(Point screen) =>
			Camera.ToVector2() + (screen - Destination.Location).ToVector2() / Scale;

		public Vector2 WorldToScreen(Vector2 world) =>
			Destination.Location.ToVector2() + (world - Camera.ToVector2()) * Scale;

		/// <summary>
		/// The map tile under a screen position, or null when the position is
		/// outside the drawn map or outside the tile grid.
		/// </summary>
		public Point? TileAt(Point screen, Point tileSize, Point mapSize)
		{
			if (!Destination.Contains(screen))
				return null;
			var world = ScreenToWorld(screen);
			var x = (int)Math.Floor(world.X / tileSize.X);
			var y = (int)Math.Floor(world.Y / tileSize.Y);
			return x >= 0 && y >= 0 && x < mapSize.X && y < mapSize.Y ? new Point(x, y) : (Point?)null;
		}

		/// <summary>
		/// The transform for drawing world positions into the render buffer: moves
		/// the camera to the origin, then scales by <see cref="RenderScale"/>.
		/// </summary>
		public Matrix RenderTransform =>
			Matrix.CreateTranslation(-Camera.X, -Camera.Y, 0) * Matrix.CreateScale(RenderScale, RenderScale, 1);

		/// <summary>
		/// The world bounds for a tile grid whose sprites may stick out above the
		/// tiles (tall terrain, buildings, units) and to the sides (wide buildings,
		/// which are centred on their tile).
		/// </summary>
		public static Rectangle WorldFor(Point mapSize, Point tileSize, int tallestSprite, int widestSprite)
		{
			var top = Math.Max(0, tallestSprite - tileSize.Y);
			var side = (Math.Max(0, widestSprite - tileSize.X) + 1) / 2;
			return new Rectangle(-side, -top, mapSize.X * tileSize.X + 2 * side, mapSize.Y * tileSize.Y + top);
		}

		/// <summary>
		/// Top-left on screen of a label centred just above a tile, moved if needed to stay
		/// inside the bounds.
		/// </summary>
		public Point LabelAbove(Point tile, Point tileSize, Point labelSize, Rectangle bounds)
		{
			var topCentre = WorldToScreen(new Vector2((tile.X + 0.5f) * tileSize.X, tile.Y * tileSize.Y));
			var position = new Vector2(topCentre.X - labelSize.X / 2f, topCentre.Y - labelSize.Y);
			return KeepInside(position.ToPoint(), labelSize, bounds);
		}

		/// <summary>
		/// Moves a box (such as a context menu) so it stays inside the bounds,
		/// preferring its requested position.
		/// </summary>
		public static Point KeepInside(Point position, Point size, Rectangle bounds)
		{
			var x = Math.Max(bounds.Left, Math.Min(position.X, bounds.Right - size.X));
			var y = Math.Max(bounds.Top, Math.Min(position.Y, bounds.Bottom - size.Y));
			return new Point(x, y);
		}
	}
}
