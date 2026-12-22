using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using TBS.Core;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// Loads the game's pictures from their files (#139): the skin's, or the game's own
	/// where the skin has none. Disposes them with the screen that asked for them.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Creates textures, which needs a graphics device.")]
	internal sealed class ArtLibrary : IDisposable
	{
		private readonly GraphicsDevice _device;
		private readonly ArtManifest _manifest;
		private readonly SkinResolver _skin;
		private readonly UnitSheets _unitSheets;
		private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();

		/// <param name="device">Where the textures go.</param>
		/// <param name="manifest">The game's pictures.</param>
		/// <param name="skin">The skin's files, or null for the game's own art.</param>
		public ArtLibrary(GraphicsDevice device, ArtManifest manifest, SkinResolver skin)
		{
			_device = device;
			_manifest = manifest;
			_skin = skin;
			_unitSheets = new UnitSheets(device);
		}

		/// <summary>A whole picture, by its path in art.json. Asking again returns the same texture.</summary>
		public Texture2D Texture(string path)
		{
			if (!_textures.TryGetValue(path, out var texture))
			{
				var picture = _manifest.For(path);
				texture = FromSkin(picture) ?? FromGame(picture);
				_textures.Add(path, texture);
			}
			return texture;
		}

		/// <summary>The skin's version of a picture, or null when it has none that can be used.</summary>
		private Texture2D FromSkin(ArtPicture picture)
		{
			var file = _skin?.Load(picture);
			if (file == null)
				return null;
			try
			{
				using (var stream = new MemoryStream(file))
					return Texture2D.FromStream(_device, stream, ArtPixels.Prepare);
			}
			catch (Exception)
			{
				// The decoder has no exception of its own for a damaged picture, and a
				// player's file must never stop the game.
				_skin.ReportUnreadable(picture);
				return null;
			}
		}

		private Texture2D FromGame(ArtPicture picture)
		{
			using (var file = File.OpenRead(Path.Combine(GamePaths.ContentDirectory, picture.FileName)))
				return Texture2D.FromStream(_device, file, ArtPixels.Prepare);
		}

		/// <summary>
		/// A picture cut into sprites as art.json says. A unit's sheet gets a version for
		/// every player colour.
		/// </summary>
		/// <param name="path">The picture's path in art.json.</param>
		/// <param name="speed">Milliseconds each animation frame stays on screen.</param>
		public Sprite Sprite(string path, int speed = 500)
		{
			var picture = _manifest.For(path);
			var texture = Texture(path);
			return picture.RowsPerColour > 0
				? new Sprite(_unitSheets.WithAllColours(texture, picture.RowsPerColour, picture.Frames), picture.RowsPerColour * UnitColours.Count, picture.Frames, speed)
				: new Sprite(texture, picture.Versions, picture.Frames, speed);
		}

		public void Dispose()
		{
			_unitSheets.Dispose();
			foreach (var texture in _textures.Values)
				texture.Dispose();
			_textures.Clear();
		}
	}
}
