using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using TBS.Core;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// Loads the game's pictures from their files (#139), and disposes them with the
	/// screen that asked for them.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Creates textures, which needs a graphics device.")]
	internal sealed class ArtLibrary : IDisposable
	{
		private readonly GraphicsDevice _device;
		private readonly ArtManifest _manifest;
		private readonly UnitSheets _unitSheets;
		private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();

		public ArtLibrary(GraphicsDevice device, ArtManifest manifest)
		{
			_device = device;
			_manifest = manifest;
			_unitSheets = new UnitSheets(device);
		}

		/// <summary>A whole picture, by its path in art.json. Asking again returns the same texture.</summary>
		public Texture2D Texture(string path)
		{
			if (!_textures.TryGetValue(path, out var texture))
			{
				using (var file = File.OpenRead(Path.Combine(GamePaths.ContentDirectory, _manifest.For(path).FileName)))
					texture = Texture2D.FromStream(_device, file, ArtPixels.Prepare);
				_textures.Add(path, texture);
			}
			return texture;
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
